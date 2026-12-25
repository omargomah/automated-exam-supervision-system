using Domain.Entities;
using Domain.Enums;

namespace Domain.Interfaces.IRepositories
{
    public interface IExamSessionRepository : IRepository<ExamSession>
    {
        Task<ExamSession?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamSession>> GetByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamSession>> GetByStatusAsync(ExamSessionStatus status, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamSession>> GetUpcomingSessionsAsync(DateTime fromUtc, CancellationToken cancellationToken = default);
        Task<ExamSession?> GetActiveByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamSession>> GetExpiredActiveSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ExamSession>> GetDueScheduledSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default);
        Task<bool> TryStartSessionAsync(Guid examSessionId, DateTime utcNow, CancellationToken cancellationToken = default);
        Task<T?> GetSessionByIdAsync<T>(Guid examSessionId, CancellationToken cancellationToken = default);
        Task<bool> IsClassRoomAvailableForSession(DateTime start, DateTime end, Guid classroomId);
        Task<bool> IsUserAssignedToSessionAsync(Guid userId, Guid examSessionId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Guid>> GetRecipientUserIdsAsync(Guid examSessionId, CancellationToken cancellationToken = default);
    }
}
