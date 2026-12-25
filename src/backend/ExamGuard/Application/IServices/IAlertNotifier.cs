using Application.Notifications.AlertCreated;
using Application.Notifications.AlertStatusChanged;
using Application.Notifications.ExamSessionCompleted;

namespace Application.IServices
{
    public interface IAlertNotifier
    {
        Task NotifyAlertCreatedAsync(AlertNotificationDto alert, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default);
        Task NotifyAlertStatusChangedAsync(AlertStatusChangedDto statusChanged, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default);
        Task NotifyExamSessionAlertsClearedAsync(ExamSessionAlertsClearedDto alertsCleared, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default);
    }
}
