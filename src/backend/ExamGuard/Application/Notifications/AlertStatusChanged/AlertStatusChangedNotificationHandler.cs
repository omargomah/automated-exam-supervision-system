using Application.IServices;
using Application.Notifications.PendingAlertsChanged;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Mapster;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.AlertStatusChanged
{
    public sealed class AlertStatusChangedNotificationHandler : INotificationHandler<AlertStatusChangedNotification>
    {
        private readonly IAlertEventRepository _alertEventRepository;
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IAlertNotifier _alertNotifier;
        private readonly IExamSessionNotifier _examSessionNotifier;
        private readonly ILogger<AlertStatusChangedNotificationHandler> _logger;

        public AlertStatusChangedNotificationHandler(
            IAlertEventRepository alertEventRepository,
            IExamSessionRepository examSessionRepository,
            IAlertNotifier alertNotifier,
            IExamSessionNotifier examSessionNotifier,
            ILogger<AlertStatusChangedNotificationHandler> logger)
        {
            _alertEventRepository = alertEventRepository;
            _examSessionRepository = examSessionRepository;
            _alertNotifier = alertNotifier;
            _examSessionNotifier = examSessionNotifier;
            _logger = logger;
        }

        public async Task Handle(AlertStatusChangedNotification notification, CancellationToken cancellationToken)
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
                    "Failed to resolve recipients for AlertStatusChanged notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
                return;
            }

            try
            {
                var alertStatusChangedDto = notification.Adapt<AlertStatusChangedDto>();
                await _alertNotifier.NotifyAlertStatusChangedAsync(alertStatusChangedDto, recipientUserIds, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send real-time AlertStatusChanged notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
            }

            bool wasPending = notification.PreviousStatus == AlertStatus.Pending;
            bool isPending = notification.NewStatus == AlertStatus.Pending;

            if (wasPending == isPending)
                return;

            try
            {
                int pendingCount = await _alertEventRepository.CountPendingBySessionAsync(
                    notification.ExamSessionId,
                    cancellationToken);

                var pendingAlertsChangedDto = new PendingAlertsChangedDto(
                    notification.ExamSessionId,
                    pendingCount);

                if (wasPending && !isPending)
                {
                    await _examSessionNotifier.NotifyPendingAlertsDecreasedAsync(
                        pendingAlertsChangedDto,
                        recipientUserIds,
                        cancellationToken);
                }
                else
                {
                    await _examSessionNotifier.NotifyPendingAlertsIncreasedAsync(
                        pendingAlertsChangedDto,
                        recipientUserIds,
                        cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send real-time pending alerts count notification for alert {AlertId} in exam session {ExamSessionId}.",
                    notification.AlertId,
                    notification.ExamSessionId);
            }
        }
    }
}
