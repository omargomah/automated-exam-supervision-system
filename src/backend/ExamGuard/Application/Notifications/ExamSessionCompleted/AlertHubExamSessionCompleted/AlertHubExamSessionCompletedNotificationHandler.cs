using Application.IServices;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.ExamSessionCompleted.AlertHubExamSessionCompleted
{
    public sealed class AlertHubExamSessionCompletedNotificationHandler
        : INotificationHandler<ExamSessionCompletedNotification>
    {
        private readonly IAlertNotifier _alertNotifier;
        private readonly ILogger<AlertHubExamSessionCompletedNotificationHandler> _logger;

        public AlertHubExamSessionCompletedNotificationHandler(
            IAlertNotifier alertNotifier,
            ILogger<AlertHubExamSessionCompletedNotificationHandler> logger)
        {
            _alertNotifier = alertNotifier;
            _logger = logger;
        }

        public async Task Handle(
            ExamSessionCompletedNotification notification,
            CancellationToken cancellationToken)
        {
            try
            {
                await _alertNotifier.NotifyExamSessionAlertsClearedAsync(
                    new ExamSessionAlertsClearedDto(notification.ExamSessionId),
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send ExamSessionAlertsCleared via AlertHub for session {ExamSessionId}.",
                    notification.ExamSessionId);
            }
        }
    }
}
