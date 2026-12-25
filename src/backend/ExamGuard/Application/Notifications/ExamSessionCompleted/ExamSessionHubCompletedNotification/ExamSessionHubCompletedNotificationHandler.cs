using Application.IServices;
using Domain.Interfaces.IRepositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.ExamSessionCompleted.ExamSessionHubCompletedNotification
{
    public sealed class ExamSessionHubCompletedNotificationHandler
        : INotificationHandler<ExamSessionCompletedNotification>
    {
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IExamSessionNotifier _examSessionNotifier;
        private readonly ILogger<ExamSessionHubCompletedNotificationHandler> _logger;

        public ExamSessionHubCompletedNotificationHandler(
            IExamSessionRepository examSessionRepository,
            IExamSessionNotifier examSessionNotifier,
            ILogger<ExamSessionHubCompletedNotificationHandler> logger)
        {
            _examSessionRepository = examSessionRepository;
            _examSessionNotifier = examSessionNotifier;
            _logger = logger;
        }

        public async Task Handle(
            ExamSessionCompletedNotification notification,
            CancellationToken cancellationToken)
        {
            try
            {
                var recipientUserIds = await _examSessionRepository.GetRecipientUserIdsAsync(
                    notification.ExamSessionId,
                    cancellationToken);

                var payload = new ExamSessionCompletedDto(
                    notification.ExamSessionId,
                    notification.CompletedAtUtc,
                    notification.Reason);

                await _examSessionNotifier.NotifyExamSessionCompletedAsync(payload, recipientUserIds, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send ExamSessionCompleted via ExamSessionHub for session {ExamSessionId}.",
                    notification.ExamSessionId);
            }
        }
    }
}
