using Application.ExamSessionCommandsAndQueries.Queries.GetAllExamSessions;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Queries.GetAllExamSessions;

[Collection(MapsterCollection.Name)]
public class GetAllExamSessionsQueryHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

    public GetAllExamSessionsQueryHandlerTests(MapsterTestFixture _) { }

    private static ExamSession CreateSession(string title, DateTime startUtc, string supervisorFirst, string roomName, bool completed = false)
    {
        var sup = ApplicationUser.Create(supervisorFirst, "Sup", $"{supervisorFirst.ToLower()}@examguard.local").Value!;
        var room = Classroom.Create(roomName, 20).Value!;
        var s = ExamSession.Create(title, startUtc, startUtc.AddHours(2), sup.Id, room.Id, "s@examguard.local").Value!;
        typeof(ExamSession).GetProperty(nameof(ExamSession.CreatedBy))!.SetValue(s, sup);
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(s, room);
        if (completed) s.Complete();
        return s;
    }

    [Fact]
    public async Task Handle_AppliesFiltersOrderingAndIncludeCompleted()
    {
        var s1 = CreateSession("Math Final", NowUtc.AddDays(1), "Omar", "Hall A");
        var s2 = CreateSession("Physics Midterm", NowUtc.AddDays(2), "Sara", "Hall B");
        var s3 = CreateSession("Math Completed", NowUtc.AddDays(3), "Omar", "Hall A", completed: true);
        var repo = new FakeExamSessionRepository([s1, s2, s3]);
        var handler = new GetAllExamSessionsQueryHandler(repo);

        var activeOnly = await handler.Handle(new GetAllExamSessionsQuery(1, 10, "  Math  ", null, null, null, null, false), CancellationToken.None);
        activeOnly.Items.Should().ContainSingle(i => i.ExamSessionId == s1.Id);

        var withCompleted = await handler.Handle(new GetAllExamSessionsQuery(1, 10, "Math", null, null, null, OrderTypes.Ascending, true), CancellationToken.None);
        withCompleted.Items.Select(i => i.ExamSessionId).Should().Equal(s1.Id, s3.Id);

        var bySupervisorAndRoom = await handler.Handle(new GetAllExamSessionsQuery(1, 10, null, DateOnly.FromDateTime(s2.StartTime), "Sara", "Hall B", null, false), CancellationToken.None);
        bySupervisorAndRoom.Items.Should().ContainSingle(i => i.ExamSessionId == s2.Id);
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
