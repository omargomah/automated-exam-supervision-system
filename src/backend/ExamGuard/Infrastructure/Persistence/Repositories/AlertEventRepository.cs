using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Infrastructure.Persistence.Data;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    public class AlertEventRepository : Repository<AlertEvent>, IAlertEventRepository
    {
        public AlertEventRepository(ApplicationDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<IReadOnlyList<AlertEvent>> GetByExamSessionIdAsync(Guid examSessionId, CancellationToken cancellationToken = default) =>
            await _set.Where(ae => ae.ExamSessionId == examSessionId)
                      .OrderByDescending(ae => ae.CreatedAt)
                      .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<AlertEvent>> GetByStatusAsync(AlertStatus status, CancellationToken cancellationToken = default) =>
            await _set.Where(ae => ae.Status == status)
                      .OrderByDescending(ae => ae.CreatedAt)
                      .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<AlertEvent>> GetPendingAlertsBySessionAsync(Guid examSessionId, CancellationToken cancellationToken = default) =>
            await _set.Where(ae => ae.ExamSessionId == examSessionId && ae.Status == AlertStatus.Pending)
                      .OrderByDescending(ae => ae.CreatedAt)
                      .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<T>> GetAlertsSinceAsync<T>(Guid examSessionId, DateTime since, int maxCount = 100, CancellationToken cancellationToken = default) =>
            await _set.Where(ae => ae.ExamSessionId == examSessionId && ae.CreatedAt > since)
                      .OrderBy(ae => ae.CreatedAt)
                      .Take(maxCount)
                      .ProjectToType<T>()
                      .ToListAsync(cancellationToken);

        public async Task<T?> GetAlertByIdAsync<T>(Guid alertId, CancellationToken cancellationToken = default) =>
            await _set.Where(ae => ae.Id == alertId)
                      .ProjectToType<T>()
                      .FirstOrDefaultAsync(cancellationToken);


        public async Task<bool> IsAlertExistAndPending(Guid alertId, CancellationToken cancellationToken = default)
        {
            var alert = await _set.FirstOrDefaultAsync(ae => ae.Id == alertId, cancellationToken);
            return alert != null && alert.Status == AlertStatus.Pending;
        }

        public async Task<int> CountPendingBySessionAsync(Guid examSessionId, CancellationToken cancellationToken = default) =>
            await _set.CountAsync(
                ae => ae.ExamSessionId == examSessionId && ae.Status == AlertStatus.Pending,
                cancellationToken);
    }
}
