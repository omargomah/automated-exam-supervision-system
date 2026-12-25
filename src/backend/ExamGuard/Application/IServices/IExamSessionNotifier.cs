using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.PendingAlertsChanged;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;

namespace Application.IServices
{
    public interface IExamSessionNotifier
    {
        Task NotifyExamSessionCompletedAsync(
            ExamSessionCompletedDto examSessionCompleted,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default);
        Task NotifyExamSessionStartedAsync(
            GetProctorActiveExamSessionsResponse examSessionStarted,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default);
        Task NotifyPendingAlertsIncreasedAsync(
            PendingAlertsChangedDto pendingAlertsChanged,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default);
        Task NotifyPendingAlertsDecreasedAsync(
            PendingAlertsChangedDto pendingAlertsChanged,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default);
    }
}
