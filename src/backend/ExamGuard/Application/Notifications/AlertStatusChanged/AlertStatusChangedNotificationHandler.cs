using Application.IServices;
using Mapster;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.AlertStatusChanged
{
    public sealed class AlertStatusChangedNotificationHandler : INotificationHandler<AlertStatusChangedNotification>
    {
        private readonly IAlertNotifier _alertNotifier;
        private readonly ILogger<AlertStatusChangedNotificationHandler> _logger;

        public AlertStatusChangedNotificationHandler(
            IAlertNotifier alertNotifier,
            ILogger<AlertStatusChangedNotificationHandler> logger)
        {
            _alertNotifier = alertNotifier;
            _logger = logger;
        }

        public async Task Handle(AlertStatusChangedNotification notification, CancellationToken cancellationToken)
        {
            try
            {
                var alertStatusChangedDto = notification.Adapt<AlertStatusChangedDto>();
                await _alertNotifier.NotifyAlertStatusChangedAsync(alertStatusChangedDto, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send real-time AlertStatusChanged notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
            }
        }
    }
}
