using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Infrastructure.Persistence.Data;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    public class ExamSessionRepository : Repository<ExamSession>, IExamSessionRepository
    {
        public ExamSessionRepository(ApplicationDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<ExamSession?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
            await _set.Include(es => es.Classroom)
                      .Include(es => es.CreatedBy)
                       .Include(es => es.Proctors)
                      .Include(es => es.ExamSeatAssignments)
                      .SingleOrDefaultAsync(es => es.Id == id, cancellationToken);

        public async Task<IReadOnlyList<ExamSession>> GetByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) =>
            await _set.Where(es => es.ClassroomId == classroomId).ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<ExamSession>> GetByStatusAsync(ExamSessionStatus status, CancellationToken cancellationToken = default) =>
            await _set.Where(es => es.Status == status).ToListAsync(cancellationToken);
        public async Task<ExamSession?> GetActiveByClassroomIdAsync(Guid classroomId, CancellationToken cancellationToken = default) =>
            await _set.AsNoTracking()
                      .Where(es => es.ClassroomId == classroomId && es.Status == ExamSessionStatus.Active)
                      .OrderByDescending(es => es.StartTime)
                      .FirstOrDefaultAsync(cancellationToken);

        public async Task<IReadOnlyList<ExamSession>> GetExpiredActiveSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
            await _set.Where(es => es.Status != ExamSessionStatus.Completed && es.EndTime <= utcNow)
                      .OrderBy(es => es.EndTime)
                      .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<ExamSession>> GetDueScheduledSessionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
            await _set.AsNoTracking()
                      .Where(es => es.Status == ExamSessionStatus.Scheduled
                                   && es.StartTime <= utcNow
                                   && es.EndTime > utcNow)
                      .OrderBy(es => es.StartTime)
                      .ToListAsync(cancellationToken);

        public async Task<bool> TryStartSessionAsync(Guid examSessionId, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            int affectedRows = await _set
                .Where(es => es.Id == examSessionId
                             && es.Status == ExamSessionStatus.Scheduled
                             && es.StartTime <= utcNow
                             && es.EndTime > utcNow)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(es => es.Status, ExamSessionStatus.Active),
                    cancellationToken);

            return affectedRows > 0;
        }

        public async Task<T?> GetSessionByIdAsync<T>(Guid examSessionId, CancellationToken cancellationToken = default) =>
            await _set.AsNoTracking()
                      .Where(es => es.Id == examSessionId)
                      .ProjectToType<T>()
                      .FirstOrDefaultAsync(cancellationToken);

        public async Task<bool> IsClassRoomAvailableForSession(DateTime start, DateTime end, Guid classroomId) =>
            !await _set.AnyAsync(es => es.ClassroomId == classroomId &&
                                        ((start >= es.StartTime && start < es.EndTime) ||
                                         (end > es.StartTime && end <= es.EndTime) ||
                                         (start <= es.StartTime && end >= es.EndTime)));
        public async Task<IReadOnlyList<ExamSession>> GetUpcomingSessionsAsync(DateTime fromUtc, CancellationToken cancellationToken = default) =>
            await _set.Where(es => es.StartTime >= fromUtc && es.Status == ExamSessionStatus.Scheduled)
                      .OrderBy(es => es.StartTime)
                      .ToListAsync(cancellationToken);

        public async Task<bool> IsUserAssignedToSessionAsync(Guid userId, Guid examSessionId, CancellationToken cancellationToken = default) =>
            await _set.AnyAsync(
                es => es.Id == examSessionId
                      && (es.CreatedById == userId || es.Proctors.Any(p => p.Id == userId)),
                cancellationToken);

        public async Task<IReadOnlyList<Guid>> GetRecipientUserIdsAsync(
            Guid examSessionId,
            CancellationToken cancellationToken = default)
        {
            var session = await _set
                .AsNoTracking()
                .Where(es => es.Id == examSessionId)
                .Select(es => new
                {
                    es.CreatedById,
                    ProctorIds = es.Proctors.Select(p => p.Id).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (session is null)
            {
                return [];
            }

            var recipientIds = new HashSet<Guid>(session.ProctorIds)
            {
                session.CreatedById
            };

            return recipientIds.ToList();
        }
    }
}
