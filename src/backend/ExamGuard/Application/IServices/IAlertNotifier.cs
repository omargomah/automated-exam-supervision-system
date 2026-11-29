using Application.Notifications.AlertCreated;
using Application.Notifications.AlertStatusChanged;

namespace Application.IServices
{
    public interface IAlertNotifier
    {
        Task NotifyAlertCreatedAsync(AlertNotificationDto alert, CancellationToken cancellationToken = default);
        Task NotifyAlertStatusChangedAsync(AlertStatusChangedDto statusChanged, CancellationToken cancellationToken = default);
    }
}
