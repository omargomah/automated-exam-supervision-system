using Application.ExamSessionCommandsAndQueries.Commands.CompleteExpiredExamSessions;
using Application.Notifications.ExamSessionCompleted;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;

namespace Architecture
{
    public class CompleteExpiredExamSessionsCommandHandlerTests
    {
        private static readonly DateTime NowUtc = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public async Task Handle_WhenActiveSessionExpired_MarksCompletedWritesAuditAndPublishesNotification()
        {
            var expired = CreateSession("Expired Exam", NowUtc.AddHours(-2), NowUtc.AddMinutes(-1), ExamSessionStatus.Active);
            var (handler, auditRepo, unitOfWork, publisher) = CreateHandler([expired]);

            var result = await handler.Handle(new CompleteExpiredExamSessionsCommand(), CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(1);
            expired.Status.Should().Be(ExamSessionStatus.Completed);
            unitOfWork.SaveCalls.Should().Be(1);
            auditRepo.AddedLogs.Should().ContainSingle(l =>
                l.EntityId == expired.Id &&
                l.EntityName == nameof(ExamSession) &&
                l.Details != null && l.Details.Contains("System"));
            publisher.Notifications
            .OfType<ExamSessionCompletedNotification>()
            .Should().ContainSingle(completed =>
                completed.ExamSessionId == expired.Id &&
                completed.CompletedAtUtc == NowUtc);

        }

        [Fact]
        public async Task Handle_WhenActiveSessionNotExpired_LeavesSessionUntouched()
        {
            var active = CreateSession("Ongoing Exam", NowUtc.AddMinutes(-30), NowUtc.AddMinutes(30), ExamSessionStatus.Active);
            var (handler, auditRepo, unitOfWork, publisher) = CreateHandler([active]);

            var result = await handler.Handle(new CompleteExpiredExamSessionsCommand(), CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(0);
            active.Status.Should().Be(ExamSessionStatus.Active);
            unitOfWork.SaveCalls.Should().Be(0);
            auditRepo.AddedLogs.Should().BeEmpty();
            publisher.Notifications.Should().BeEmpty();
        }

        [Theory]
        [InlineData(ExamSessionStatus.Scheduled)]
        [InlineData(ExamSessionStatus.Paused)]
        [InlineData(ExamSessionStatus.Completed)]
        public async Task Handle_WhenSessionIsNotActive_LeavesSessionUntouched(ExamSessionStatus status)
        {
            var session = CreateSession("Non-Active Exam", NowUtc.AddHours(-2), NowUtc.AddMinutes(-5), status);
            var (handler, auditRepo, unitOfWork, publisher) = CreateHandler([session]);

            var result = await handler.Handle(new CompleteExpiredExamSessionsCommand(), CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(0);
            session.Status.Should().Be(status);
            unitOfWork.SaveCalls.Should().Be(0);
            auditRepo.AddedLogs.Should().BeEmpty();
            publisher.Notifications.Should().BeEmpty();
        }

        [Fact]
        public async Task Handle_WhenEndTimeEqualsNow_MarksCompleted()
        {
            var boundary = CreateSession("Boundary Exam", NowUtc.AddHours(-1), NowUtc, ExamSessionStatus.Active);
            var (handler, auditRepo, unitOfWork, publisher) = CreateHandler([boundary]);

            var result = await handler.Handle(new CompleteExpiredExamSessionsCommand(), CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(1);
            boundary.Status.Should().Be(ExamSessionStatus.Completed);
            unitOfWork.SaveCalls.Should().Be(1);
            auditRepo.AddedLogs.Should().ContainSingle();
            publisher.Notifications.Should().ContainSingle();
        }

        [Fact]
        public async Task Handle_WhenConcurrencyConflictOccurs_ReturnsZeroWithoutPublishing()
        {
            var expired = CreateSession("Racing Exam", NowUtc.AddHours(-2), NowUtc.AddMinutes(-1), ExamSessionStatus.Active);
            var (handler, _, unitOfWork, publisher) = CreateHandler([expired]);
            unitOfWork.ThrowConcurrencyConflict = true;

            var result = await handler.Handle(new CompleteExpiredExamSessionsCommand(), CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(0);
            publisher.Notifications.Should().BeEmpty();
        }

        private static (
            CompleteExpiredExamSessionsCommandHandler Handler,
            FakeAuditLogRepository AuditRepo,
            FakeUnitOfWork UnitOfWork,
            FakePublisher Publisher) CreateHandler(List<ExamSession> sessions)
        {
            var sessionRepo = new FakeExamSessionRepository(sessions);
            var auditRepo = new FakeAuditLogRepository();
            var unitOfWork = new FakeUnitOfWork();
            var publisher = new FakePublisher();
            var timeProvider = new FixedTimeProvider(NowUtc);

            var handler = new CompleteExpiredExamSessionsCommandHandler(
                sessionRepo,
                auditRepo,
                unitOfWork,
                publisher,
                timeProvider,
                NullLogger<CompleteExpiredExamSessionsCommandHandler>.Instance);

            return (handler, auditRepo, unitOfWork, publisher);
        }

        private static ExamSession CreateSession(
            string title,
            DateTime startUtc,
            DateTime endUtc,
            ExamSessionStatus targetStatus)
        {
            var session = ExamSession.Create(
                title,
                startUtc,
                endUtc,
                Guid.NewGuid(),
                Guid.NewGuid(),
                "staff@examguard.local").Value!;

            if (targetStatus == ExamSessionStatus.Active)
            {
                session.Start();
            }
            else if (targetStatus == ExamSessionStatus.Paused)
            {
                session.Start();
                session.Pause();
            }
            else if (targetStatus == ExamSessionStatus.Completed)
            {
                session.Complete();
            }

            return session;
        }

        private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public int SaveCalls { get; private set; }
            public bool ThrowConcurrencyConflict { get; set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            {
                SaveCalls++;
                if (ThrowConcurrencyConflict)
                {
                    throw new ConcurrencyConflictException("Simulated concurrency conflict.");
                }

                return Task.FromResult(1);
            }
        }

        private sealed class FakePublisher : IPublisher
        {
            public List<object> Notifications { get; } = [];

            public Task Publish(object notification, CancellationToken cancellationToken = default)
            {
                Notifications.Add(notification);
                return Task.CompletedTask;
            }

            public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
                where TNotification : INotification
            {
                Notifications.Add(notification);
                return Task.CompletedTask;
            }
        }

        private sealed class FakeAuditLogRepository : IAuditLogRepository
        {
            public List<AuditLog> AddedLogs { get; } = [];

            public ValueTask AddAsync(AuditLog entity, CancellationToken cancellationToken = default)
            {
                AddedLogs.Add(entity);
                return ValueTask.CompletedTask;
            }

            public Task<AuditLog?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<AuditLog>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public void Update(AuditLog entity) => throw new NotImplementedException();
            public void Delete(AuditLog entity) => throw new NotImplementedException();
            public IQueryable<AuditLog> GetQuery() => throw new NotImplementedException();
            public Task<PaginateList<itemType>> ExecutePaginationAsync<itemType>(IQueryable<itemType> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<AuditLog>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<AuditLog>> GetByEntityAsync(string entityName, Guid? entityId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<AuditLog>> GetRecentLogsAsync(int count, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        }

        private sealed class FakeExamSessionRepository(List<ExamSession> sessions) : IExamSessionRepository
        {
            public Task<IReadOnlyList<ExamSession>> GetExpiredActiveSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default)
            {
                IReadOnlyList<ExamSession> result = sessions
                    .Where(s => s.Status == ExamSessionStatus.Active && s.EndTime <= utcNow)
                    .ToList();
                return Task.FromResult(result);
            }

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
            public Task<ExamSession?> GetActiveByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> IsClassRoomAvailableForSession(DateTime start, DateTime end, Guid classroomId) => throw new NotImplementedException();
            public Task<bool> IsUserAssignedToSessionAsync(Guid userId, Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<Guid>> GetRecipientUserIdsAsync(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<IReadOnlyList<ExamSession>> GetDueScheduledSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<bool> TryStartSessionAsync(Guid examSessionId, DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<T?> GetSessionByIdAsync<T>(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        }
    }
}
