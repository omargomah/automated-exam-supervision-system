using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;

namespace Application.UnitTests.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;

[Collection(MapsterCollection.Name)]
public class GetProctorActiveExamSessionsQueryHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

    public GetProctorActiveExamSessionsQueryHandlerTests(MapsterTestFixture _) { }

    [Fact]
    public async Task Handle_ReturnsOnlyActiveSessionsAssignedToProctorOrderedByStartTimeDesc()
    {
        var proctor = ApplicationUser.Create("Test", "Proctor", "p@examguard.local").Value!;
        var room = Classroom.Create("Hall A", 20).Value!;

        ExamSession Make(string title, DateTime start, bool active, bool assign)
        {
            var s = ExamSession.Create(title, start, start.AddHours(2), Guid.NewGuid(), room.Id, "s@examguard.local").Value!;
            typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(s, room);
            if (active) s.Start();
            if (assign) s.AddProctor(proctor);
            return s;
        }

        var older = Make("Older", NowUtc.AddMinutes(-30), active: true, assign: true);
        var newer = Make("Newer", NowUtc.AddMinutes(-10), active: true, assign: true);
        var scheduled = Make("Scheduled", NowUtc, active: false, assign: true);
        var other = Make("Other", NowUtc, active: true, assign: false);

        var repo = new FakeExamSessionRepository([older, newer, scheduled, other]);
        var result = await new GetProctorActiveExamSessionsQueryHandler(repo)
            .Handle(new GetProctorActiveExamSessionsQuery(proctor.Id, 1, 10), CancellationToken.None);

        result.Items.Select(i => i.ExamSessionId).Should().Equal(newer.Id, older.Id);
    }

    private sealed class FakeExamSessionRepository(List<ExamSession> sessions) : IExamSessionRepository
    {
        public IQueryable<ExamSession> GetQuery() => sessions.AsQueryable();
        public Task<PaginateList<T>> ExecutePaginationAsync<T>(IQueryable<T> query, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
        {
            var items = query.ToList();
            return Task.FromResult(PaginateList<T>.CreateAsync(items, items.Count, page, pageSize));
        }
        public ValueTask AddAsync(ExamSession entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ExamSession?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ExamSession>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(ExamSession entity) => throw new NotImplementedException();
        public void Delete(ExamSession entity) => throw new NotImplementedException();
        public Task<ExamSession?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ExamSession>> GetByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ExamSession>> GetByStatusAsync(ExamSessionStatus status, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ExamSession>> GetUpcomingSessionsAsync(DateTime fromUtc, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ExamSession?> GetActiveByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> IsClassRoomAvailableForSession(DateTime start, DateTime end, Guid classroomId) => throw new NotImplementedException();
        public Task<bool> IsUserAssignedToSessionAsync(Guid userId, Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Guid>> GetRecipientUserIdsAsync(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ExamSession>> GetDueScheduledSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ExamSession>> GetExpiredActiveSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> TryStartSessionAsync(Guid examSessionId, DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<T?> GetSessionByIdAsync<T>(Guid examSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
