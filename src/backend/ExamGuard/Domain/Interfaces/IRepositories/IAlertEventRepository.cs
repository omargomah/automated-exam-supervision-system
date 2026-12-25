using Domain.Entities;
using Domain.Enums;

namespace Domain.Interfaces.IRepositories
{
    public interface IAlertEventRepository : IRepository<AlertEvent>
    {
        Task<IReadOnlyList<AlertEvent>> GetByExamSessionIdAsync(Guid examSessionId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AlertEvent>> GetByStatusAsync(AlertStatus status, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AlertEvent>> GetPendingAlertsBySessionAsync(Guid examSessionId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<T>> GetAlertsSinceAsync<T>(Guid examSessionId, DateTime since, int maxCount = 100, CancellationToken cancellationToken = default);
        Task<T?> GetAlertByIdAsync<T>(Guid alertId, CancellationToken cancellationToken = default);
        Task<bool> IsAlertExistAndPending(Guid alertId, CancellationToken cancellationToken = default);
        Task<int> CountPendingBySessionAsync(Guid examSessionId, CancellationToken cancellationToken = default);

    }
}
