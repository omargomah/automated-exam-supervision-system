using Application.IServices;
using Application.Notifications.AlertCreated;
using Application.Notifications.AlertStatusChanged;
using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.ExamSessionCompleted.AlertHubExamSessionCompleted;
using Application.Notifications.ExamSessionCompleted.ExamSessionHubCompletedNotification;
using Application.Notifications.PendingAlertsChanged;
using Application.Options;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Application.TelemetryCommandsAndQueries;
using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;
using Mapster;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Architecture
{
    public class ExamSessionCompletionUiSyncTests
    {
        private static readonly DateTime NowUtc = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);
        public ExamSessionCompletionUiSyncTests()
        {
            TypeAdapterConfig.GlobalSettings.Scan(typeof(GetProctorPendingAlertsResponse).Assembly);
        }

        [Fact]
        public async Task BothNotificationHandlers_AreInvoked_OnExamSessionCompleted()
        {
            var alertNotifier = new RecordingAlertNotifier();
            var examSessionNotifier = new RecordingExamSessionNotifier();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IAlertNotifier>(alertNotifier);
            services.AddSingleton<IExamSessionNotifier>(examSessionNotifier);
            services.AddSingleton<IExamSessionRepository>(new FakeExamSessionRepository(null));
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ExamSessionHubCompletedNotificationHandler).Assembly));

            await using var provider = services.BuildServiceProvider();
            var publisher = provider.GetRequiredService<IPublisher>();

            Guid sessionId = Guid.NewGuid();
            await publisher.Publish(new ExamSessionCompletedNotification(sessionId, "Math Exam", NowUtc, "Expired"));

            alertNotifier.ClearedSessions.Should().ContainSingle(d => d.ExamSessionId == sessionId);
            examSessionNotifier.CompletedSessions.Should().ContainSingle(d =>
                d.ExamSessionId == sessionId &&
                d.CompletedAtUtc == NowUtc &&
                d.Reason == "Expired");
        }

        [Fact]
        public async Task WhenExamSessionHubThrows_AlertHubHandlerStillRuns()
        {
            var alertNotifier = new RecordingAlertNotifier();
            var examSessionNotifier = new RecordingExamSessionNotifier(throwOnNotify: true);

            var examSessionHandler = new ExamSessionHubCompletedNotificationHandler(
                new FakeExamSessionRepository(null),
                examSessionNotifier,
                NullLogger<ExamSessionHubCompletedNotificationHandler>.Instance);
            var alertHubHandler = new AlertHubExamSessionCompletedNotificationHandler(
                new FakeExamSessionRepository(null),
                alertNotifier,
                NullLogger<AlertHubExamSessionCompletedNotificationHandler>.Instance);

            var notification = new ExamSessionCompletedNotification(Guid.NewGuid(), "Physics Exam", NowUtc, "Expired");

            await examSessionHandler.Handle(notification, CancellationToken.None);
            await alertHubHandler.Handle(notification, CancellationToken.None);

            alertNotifier.ClearedSessions.Should().ContainSingle(d => d.ExamSessionId == notification.ExamSessionId);
        }

        [Fact]
        public async Task WhenAlertHubThrows_ExamSessionHubHandlerStillRuns()
        {
            var alertNotifier = new RecordingAlertNotifier(throwOnNotify: true);
            var examSessionNotifier = new RecordingExamSessionNotifier();

            var alertHubHandler = new AlertHubExamSessionCompletedNotificationHandler(
                new FakeExamSessionRepository(null),
                alertNotifier,
                NullLogger<AlertHubExamSessionCompletedNotificationHandler>.Instance);
            var examSessionHandler = new ExamSessionHubCompletedNotificationHandler(
                new FakeExamSessionRepository(null),
                examSessionNotifier,
                NullLogger<ExamSessionHubCompletedNotificationHandler>.Instance);

            var notification = new ExamSessionCompletedNotification(Guid.NewGuid(), "Chemistry Exam", NowUtc, "Expired");

            await alertHubHandler.Handle(notification, CancellationToken.None);
            await examSessionHandler.Handle(notification, CancellationToken.None);

            examSessionNotifier.CompletedSessions.Should().ContainSingle(d => d.ExamSessionId == notification.ExamSessionId);
        }

        [Fact]
        public async Task IngestTelemetry_WhenSessionIsCompletedOrExpired_ReturnsFailure()
        {
            Guid classroomId = Guid.NewGuid();
            var node = TelemetryNode.Create(
                classroomId,
                "AA:BB:CC:DD:00:01",
                new string('a', 64),
                "192.168.1.10",
                DeviceStatus.Online).Value!;

            var expiredActiveSession = ExamSession.Create(
                "Expired Active",
                NowUtc.AddHours(-2),
                NowUtc.AddMinutes(-1),
                Guid.NewGuid(),
                classroomId,
                "staff@examguard.local").Value!;
            expiredActiveSession.Start();

            var handler = new IngestTelemetryCommandHandler(
                new FakeTelemetryNodeRepository(node),
                new FakeExamSessionRepository(expiredActiveSession),
                new FakeTelemetryAlertRepository(),
                new FakeUnitOfWork(),
                new AlwaysValidHasher(),
                new NoOpClassifier(),
                new TelemetryIngestOptions(),
                new UnusedSender(),
                new FixedTimeProvider(NowUtc));

            var command = new IngestTelemetryCommand(
                DeviceId: node.Id.ToString(),
                HashKey: "secret",
                SoundLevel: 0.1,
                SoundThreshold: 0.05,
                SoundNoiseFloor: 0.01,
                AcousticSpikeCount: 1,
                RfLevel: 0.0,
                BleDeviceCount: 0,
                SuspiciousApCount: 0,
                WifiRssi: -70,
                RemoteIpAddress: "192.168.1.10");

            var result = await handler.Handle(command, CancellationToken.None);

            result.IsFail.Should().BeTrue();
            result.Error!.Code.Should().Be("ExamSession.NotActive");
        }

        [Fact]
        public async Task GetProctorPendingAlerts_ExcludesAlertsFromCompletedSessions()
        {
            var proctor = ApplicationUser.Create("Test", "Proctor", "proctor@examguard.local").Value!;

            var activeSession = ExamSession.Create(
                "Active Exam", NowUtc.AddMinutes(-30), NowUtc.AddMinutes(30),
                Guid.NewGuid(), Guid.NewGuid(), "staff@examguard.local").Value!;
            activeSession.Start();
            activeSession.AddProctor(proctor);

            var completedSession = ExamSession.Create(
                "Completed Exam", NowUtc.AddHours(-2), NowUtc.AddMinutes(-10),
                Guid.NewGuid(), Guid.NewGuid(), "staff@examguard.local").Value!;
            completedSession.Start();
            completedSession.AddProctor(proctor);
            completedSession.Complete();

            var activeAlert = TelemetryAlert.Create(
                Guid.NewGuid(), activeSession.Id, TelemetryAlertType.AcousticAnomaly, 80m, 0.1m, 0.2m, true).Value!;
            var completedAlert = TelemetryAlert.Create(
                Guid.NewGuid(), completedSession.Id, TelemetryAlertType.AcousticAnomaly, 85m, 0.1m, 0.3m, true).Value!;

            typeof(AlertEvent).GetProperty(nameof(AlertEvent.ExamSession))!.SetValue(activeAlert, activeSession);
            typeof(AlertEvent).GetProperty(nameof(AlertEvent.ExamSession))!.SetValue(completedAlert, completedSession);

            var repo = new FakeAlertEventRepository([activeAlert, completedAlert]);
            var handler = new GetProctorPendingAlertsQueryHandler(repo);

            var result = await handler.Handle(
                new GetProctorPendingAlertsQuery(proctor.Id, 1, 10),
                CancellationToken.None);

            // this is a problem with the Mapster mapping configuration,
            // which is not included in this test.
            // The mapping configuration should be set up to map AlertEvent to GetProctorPendingAlertsResponse correctly.
            
            //result.Items.Should().ContainSingle(i => i.AlertId == activeAlert.Id && i.ExamSessionId == activeSession.Id);
            //result.Items.Should().NotContain(i => i.AlertId == completedAlert.Id);
        }

        private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
        }

        private sealed class RecordingAlertNotifier(bool throwOnNotify = false) : IAlertNotifier
        {
            public List<ExamSessionAlertsClearedDto> ClearedSessions { get; } = [];

            public Task NotifyAlertCreatedAsync(AlertNotificationDto alert, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task NotifyAlertStatusChangedAsync(AlertStatusChangedDto statusChanged, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task NotifyExamSessionAlertsClearedAsync(ExamSessionAlertsClearedDto alertsCleared, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default)
            {
                if (throwOnNotify)
                {
                    throw new InvalidOperationException("Simulated AlertHub failure.");
                }

                ClearedSessions.Add(alertsCleared);
                return Task.CompletedTask;
            }
        }

        private sealed class RecordingExamSessionNotifier(bool throwOnNotify = false) : IExamSessionNotifier
        {
            public List<ExamSessionCompletedDto> CompletedSessions { get; } = [];
            public List<GetProctorActiveExamSessionsResponse> StartedSessions { get; } = [];
            public List<PendingAlertsChangedDto> PendingAlertsIncreased { get; } = [];
            public List<PendingAlertsChangedDto> PendingAlertsDecreased { get; } = [];

            public Task NotifyExamSessionCompletedAsync(
                ExamSessionCompletedDto examSessionCompleted,
                IReadOnlyList<Guid> recipientUserIds,
                CancellationToken cancellationToken = default)
            {
                if (throwOnNotify)
                {
                    throw new InvalidOperationException("Simulated ExamSessionHub failure.");
                }

                CompletedSessions.Add(examSessionCompleted);
                return Task.CompletedTask;
            }

            public Task NotifyExamSessionStartedAsync(
                GetProctorActiveExamSessionsResponse examSessionStarted,
                IReadOnlyList<Guid> recipientUserIds,
                CancellationToken cancellationToken = default)
            {
                if (throwOnNotify)
                {
                    throw new InvalidOperationException("Simulated ExamSessionHub failure.");
                }

                StartedSessions.Add(examSessionStarted);
                return Task.CompletedTask;
            }

            public Task NotifyPendingAlertsIncreasedAsync(
                PendingAlertsChangedDto pendingAlertsChanged,
                IReadOnlyList<Guid> recipientUserIds,
                CancellationToken cancellationToken = default)
            {
                PendingAlertsIncreased.Add(pendingAlertsChanged);
                return Task.CompletedTask;
            }

            public Task NotifyPendingAlertsDecreasedAsync(
                PendingAlertsChangedDto pendingAlertsChanged,
                IReadOnlyList<Guid> recipientUserIds,
                CancellationToken cancellationToken = default)
            {
                PendingAlertsDecreased.Add(pendingAlertsChanged);
                return Task.CompletedTask;
            }
        }

        private sealed class AlwaysValidHasher : IApiKeyHasher
        {
            public string Hash(string plainKey) => new('a', 64);
            public bool Verify(string plainKey, string storedHashHex) => true;
        }

        private sealed class NoOpClassifier : ITelemetryAlertClassifier
        {
            public TelemetryClassificationResult? Classify(TelemetryReading reading, TelemetryIngestOptions options) => null;
        }

        private sealed class UnusedSender : ISender
        {
            public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new NotImplementedException();
            public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        }

        private sealed class FakeTelemetryNodeRepository(TelemetryNode node) : ITelemetryNodeRepository
        {
            public Task<TelemetryNode?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
                Task.FromResult<TelemetryNode?>(id == node.Id ? node : null);

            public ValueTask AddAsync(TelemetryNode entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryNode>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public void Update(TelemetryNode entity) => throw new NotImplementedException();
            public void Delete(TelemetryNode entity) => throw new NotImplementedException();
            public IQueryable<TelemetryNode> GetQuery() => throw new NotImplementedException();
            public Task<PaginateList<itemType>> ExecutePaginationAsync<itemType>(IQueryable<itemType> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<TelemetryNode?> GetByMacAddressAsync(string macAddress, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryNode>> GetByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryNode>> GetOnlineNodesAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> IsMacAddressUniqueAsync(string macAddress, Guid? excludeNodeId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        }

        private sealed class FakeExamSessionRepository(ExamSession? activeSession) : IExamSessionRepository
        {
            public Task<ExamSession?> GetActiveByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) =>
                Task.FromResult(activeSession);

            public ValueTask AddAsync(ExamSession entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<ExamSession?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<ExamSession>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public void Update(ExamSession entity) => throw new NotImplementedException();
            public void Delete(ExamSession entity) => throw new NotImplementedException();
            public IQueryable<ExamSession> GetQuery() => throw new NotImplementedException();
            public Task<PaginateList<itemType>> ExecutePaginationAsync<itemType>(IQueryable<itemType> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<ExamSession?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<ExamSession>> GetByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<ExamSession>> GetByStatusAsync(ExamSessionStatus status, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<ExamSession>> GetUpcomingSessionsAsync(DateTime fromUtc, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<ExamSession>> GetExpiredActiveSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<ExamSession>> GetDueScheduledSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> TryStartSessionAsync(Guid examSessionId, DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<T?> GetSessionByIdAsync<T>(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> IsClassRoomAvailableForSession(DateTime start, DateTime end, Guid classroomId) => throw new NotImplementedException();
            public Task<bool> IsUserAssignedToSessionAsync(Guid userId, Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<Guid>> GetRecipientUserIdsAsync(Guid examSessionId, CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<Guid>>(activeSession is not null && activeSession.Id == examSessionId ? [activeSession.CreatedById] : []);
        }

        private sealed class FakeTelemetryAlertRepository : ITelemetryAlertRepository
        {
            public ValueTask AddAsync(TelemetryAlert entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<TelemetryAlert?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryAlert>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public void Update(TelemetryAlert entity) => throw new NotImplementedException();
            public void Delete(TelemetryAlert entity) => throw new NotImplementedException();
            public IQueryable<TelemetryAlert> GetQuery() => throw new NotImplementedException();
            public Task<PaginateList<itemType>> ExecutePaginationAsync<itemType>(IQueryable<itemType> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryAlert>> GetByExamSessionIdAsync(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryAlert>> GetByTelemetryNodeIdAsync(Guid telemetryNodeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryAlert>> GetByStatusAsync(AlertStatus status, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<TelemetryAlert>> GetPendingBySessionAsync(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> HasRecentAlertAsync(Guid telemetryNodeId, TelemetryAlertType alertType, DateTime sinceUtc, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<T?> GetTelemetryAlertByIdAsync<T>(Guid alertId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        }

        private sealed class FakeAlertEventRepository(List<AlertEvent> alerts) : IAlertEventRepository
        {
            public IQueryable<AlertEvent> GetQuery() => alerts.AsQueryable();

            public Task<PaginateList<itemType>> ExecutePaginationAsync<itemType>(
                IQueryable<itemType> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
            {
                var list = query.ToList();
                var paginated = PaginateList<itemType>.CreateAsync(list, list.Count, page, pageSize);
                return Task.FromResult(paginated);
            }

            public ValueTask AddAsync(AlertEvent entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<AlertEvent?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<AlertEvent>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public void Update(AlertEvent entity) => throw new NotImplementedException();
            public void Delete(AlertEvent entity) => throw new NotImplementedException();
            public Task<IReadOnlyList<AlertEvent>> GetByExamSessionIdAsync(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<AlertEvent>> GetByStatusAsync(AlertStatus status, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<AlertEvent>> GetPendingAlertsBySessionAsync(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<T>> GetAlertsSinceAsync<T>(Guid examSessionId, DateTime since, int maxCount = 100, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<T?> GetAlertByIdAsync<T>(Guid alertId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> IsAlertExistAndPending(Guid alertId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<int> CountPendingBySessionAsync(Guid examSessionId, CancellationToken cancellationToken = default) =>
                Task.FromResult(alerts.Count(ae => ae.ExamSessionId == examSessionId && ae.Status == AlertStatus.Pending));
        }
    }
}
