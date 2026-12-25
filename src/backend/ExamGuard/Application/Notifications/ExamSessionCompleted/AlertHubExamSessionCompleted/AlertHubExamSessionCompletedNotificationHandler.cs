using Application.IServices;
using Domain.Interfaces.IRepositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.ExamSessionCompleted.AlertHubExamSessionCompleted
{
    public sealed class AlertHubExamSessionCompletedNotificationHandler
        : INotificationHandler<ExamSessionCompletedNotification>
    {
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IAlertNotifier _alertNotifier;
        private readonly ILogger<AlertHubExamSessionCompletedNotificationHandler> _logger;

        public AlertHubExamSessionCompletedNotificationHandler(
            IExamSessionRepository examSessionRepository,
            IAlertNotifier alertNotifier,
            ILogger<AlertHubExamSessionCompletedNotificationHandler> logger)
        {
            _examSessionRepository = examSessionRepository;
            _alertNotifier = alertNotifier;
            _logger = logger;
        }

        public async Task Handle(
            ExamSessionCompletedNotification notification,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<Guid> recipientUserIds;
            try
            {
                recipientUserIds = await _examSessionRepository.GetRecipientUserIdsAsync(
                    notification.ExamSessionId,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to resolve recipients for ExamSessionAlertsCleared notification for session {ExamSessionId}.",
                    notification.ExamSessionId);
                return;
            }

            try
            {
                await _alertNotifier.NotifyExamSessionAlertsClearedAsync(
                    new ExamSessionAlertsClearedDto(notification.ExamSessionId),
                    recipientUserIds,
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
