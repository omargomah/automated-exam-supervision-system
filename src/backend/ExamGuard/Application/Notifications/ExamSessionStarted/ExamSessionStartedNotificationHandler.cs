using Application.IServices;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Domain.Interfaces.IRepositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Notifications.ExamSessionStarted
{
    public sealed class ExamSessionStartedNotificationHandler
        : INotificationHandler<ExamSessionStartedNotification>
    {
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IExamSessionNotifier _examSessionNotifier;
        private readonly ILogger<ExamSessionStartedNotificationHandler> _logger;

        public ExamSessionStartedNotificationHandler(
            IExamSessionRepository examSessionRepository,
            IExamSessionNotifier examSessionNotifier,
            ILogger<ExamSessionStartedNotificationHandler> logger)
        {
            _examSessionRepository = examSessionRepository;
            _examSessionNotifier = examSessionNotifier;
            _logger = logger;
        }

        public async Task Handle(
            ExamSessionStartedNotification notification,
            CancellationToken cancellationToken)
        {
            try
            {
                var payload = await _examSessionRepository.GetSessionByIdAsync<GetProctorActiveExamSessionsResponse>(
                    notification.ExamSessionId,
                    cancellationToken);

                if (payload is null)
                {
                    _logger.LogWarning(
                        "Exam session {ExamSessionId} was not found when dispatching ExamSessionStarted notification.",
                        notification.ExamSessionId);
                    return;
                }

                var recipientUserIds = await _examSessionRepository.GetRecipientUserIdsAsync(
                    notification.ExamSessionId,
                    cancellationToken);

                await _examSessionNotifier.NotifyExamSessionStartedAsync(payload, recipientUserIds, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send ExamSessionStarted via ExamSessionHub for session {ExamSessionId}.",
                    notification.ExamSessionId);
            }
        }
    }
}
