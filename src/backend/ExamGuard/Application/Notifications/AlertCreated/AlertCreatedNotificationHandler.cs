using Application.IServices;
using Application.Notifications.PendingAlertsChanged;
using Domain.Interfaces.IRepositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.AlertCreated
{
    public sealed class AlertCreatedNotificationHandler : INotificationHandler<AlertCreatedNotification>
    {
        private readonly IAlertEventRepository _alertEventRepository;
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IAlertNotifier _alertNotifier;
        private readonly IExamSessionNotifier _examSessionNotifier;
        private readonly ILogger<AlertCreatedNotificationHandler> _logger;

        public AlertCreatedNotificationHandler(
            IAlertEventRepository alertEventRepository,
            IExamSessionRepository examSessionRepository,
            IAlertNotifier alertNotifier,
            IExamSessionNotifier examSessionNotifier,
            ILogger<AlertCreatedNotificationHandler> logger)
        {
            _alertEventRepository = alertEventRepository;
            _examSessionRepository = examSessionRepository;
            _alertNotifier = alertNotifier;
            _examSessionNotifier = examSessionNotifier;
            _logger = logger;
        }

        public async Task Handle(AlertCreatedNotification notification, CancellationToken cancellationToken)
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
                    "Failed to resolve recipients for AlertCreated notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
                return;
            }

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

                await _alertNotifier.NotifyAlertCreatedAsync(alertNotificationDto, recipientUserIds, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send real-time AlertCreated notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
            }

            try
            {
                int pendingCount = await _alertEventRepository.CountPendingBySessionAsync(
                    notification.ExamSessionId,
                    cancellationToken);

                var pendingAlertsChangedDto = new PendingAlertsChangedDto(
                    notification.ExamSessionId,
                    pendingCount);

                await _examSessionNotifier.NotifyPendingAlertsIncreasedAsync(
                    pendingAlertsChangedDto,
                    recipientUserIds,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send real-time PendingAlertsIncreased notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
            }
        }
    }
}
