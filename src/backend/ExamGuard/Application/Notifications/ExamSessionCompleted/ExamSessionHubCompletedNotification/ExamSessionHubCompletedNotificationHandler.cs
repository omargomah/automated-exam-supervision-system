using Application.IServices;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.ExamSessionCompleted.ExamSessionHubCompletedNotification
{
    public sealed class ExamSessionHubCompletedNotificationHandler
        : INotificationHandler<ExamSessionCompletedNotification>
    {
        private readonly IExamSessionNotifier _examSessionNotifier;
        private readonly ILogger<ExamSessionHubCompletedNotificationHandler> _logger;

        public ExamSessionHubCompletedNotificationHandler(
            IExamSessionNotifier examSessionNotifier,
            ILogger<ExamSessionHubCompletedNotificationHandler> logger)
        {
            _examSessionNotifier = examSessionNotifier;
            _logger = logger;
        }

        public async Task Handle(
            ExamSessionCompletedNotification notification,
            CancellationToken cancellationToken)
        {
            try
            {
                var payload = new ExamSessionCompletedDto(
                    notification.ExamSessionId,
                    notification.CompletedAtUtc,
                    notification.Reason);

                await _examSessionNotifier.NotifyExamSessionCompletedAsync(payload, cancellationToken);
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
