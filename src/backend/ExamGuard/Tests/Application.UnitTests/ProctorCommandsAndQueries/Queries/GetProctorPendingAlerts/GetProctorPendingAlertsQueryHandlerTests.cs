using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;

namespace Application.UnitTests.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;

[Collection(MapsterCollection.Name)]
public class GetProctorPendingAlertsQueryHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    public GetProctorPendingAlertsQueryHandlerTests(MapsterTestFixture _)
    {
    }

    [Fact]
    public async Task GetProctorPendingAlerts_ExcludesAlertsFromCompletedSessions()
    {
        var proctor = ApplicationUser.Create("Test", "Proctor", "proctor@examguard.local").Value!;
        var classroom = Classroom.Create("Hall A", 20).Value!;

        var activeSession = ExamSession.Create(
            "Active Exam", NowUtc.AddMinutes(-30), NowUtc.AddMinutes(30),
            Guid.NewGuid(), classroom.Id, "staff@examguard.local").Value!;
        activeSession.Start();
        activeSession.AddProctor(proctor);
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(activeSession, classroom);

        var completedSession = ExamSession.Create(
            "Completed Exam", NowUtc.AddHours(-2), NowUtc.AddMinutes(-10),
            Guid.NewGuid(), classroom.Id, "staff@examguard.local").Value!;
        completedSession.Start();
        completedSession.AddProctor(proctor);
        completedSession.Complete();
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(completedSession, classroom);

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

        result.Items.Should().ContainSingle(i => i.AlertId == activeAlert.Id && i.ExamSessionId == activeSession.Id);
        result.Items.Should().NotContain(i => i.AlertId == completedAlert.Id);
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
