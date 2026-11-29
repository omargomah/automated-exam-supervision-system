using Application.IServices;
using Domain.Interfaces.IRepositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.AlertCreated
{
    public sealed class AlertCreatedNotificationHandler : INotificationHandler<AlertCreatedNotification>
    {
        private readonly IAlertEventRepository _alertEventRepository;
        private readonly IAlertNotifier _alertNotifier;
        private readonly ILogger<AlertCreatedNotificationHandler> _logger;

        public AlertCreatedNotificationHandler(
            IAlertEventRepository alertEventRepository,
            IAlertNotifier alertNotifier,
            ILogger<AlertCreatedNotificationHandler> logger)
        {
            _alertEventRepository = alertEventRepository;
            _alertNotifier = alertNotifier;
            _logger = logger;
        }

        public async Task Handle(AlertCreatedNotification notification, CancellationToken cancellationToken)
        {
            try
            {
                var alertNotificationDto = await _alertEventRepository.GetAlertByIdAsync<AlertNotificationDto>(
                    notification.AlertId,
                    cancellationToken);

                if (alertNotificationDto is null)
                {
                    _logger.LogWarning(
                        "Alert {AlertId} was not found when dispatching real-time notification for exam session {ExamSessionId}.",
                        notification.AlertId,
                        notification.ExamSessionId);
                    return;
                }

                await _alertNotifier.NotifyAlertCreatedAsync(alertNotificationDto, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send real-time AlertCreated notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
            }
        }
    }
}
