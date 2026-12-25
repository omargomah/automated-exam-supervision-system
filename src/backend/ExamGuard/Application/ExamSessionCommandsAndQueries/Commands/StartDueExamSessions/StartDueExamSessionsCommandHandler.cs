using Application.Notifications.ExamSessionStarted;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.ExamSessionCommandsAndQueries.Commands.StartDueExamSessions
{
    public sealed class StartDueExamSessionsCommandHandler
        : IRequestHandler<StartDueExamSessionsCommand, Result<int>>
    {
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IPublisher _publisher;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<StartDueExamSessionsCommandHandler> _logger;

        public StartDueExamSessionsCommandHandler(
            IExamSessionRepository examSessionRepository,
            IPublisher publisher,
            TimeProvider timeProvider,
            ILogger<StartDueExamSessionsCommandHandler> logger)
        {
            _examSessionRepository = examSessionRepository;
            _publisher = publisher;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<Result<int>> Handle(
            StartDueExamSessionsCommand request,
            CancellationToken cancellationToken)
        {
            DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

            var dueSessions = await _examSessionRepository.GetDueScheduledSessionsAsync(
                utcNow,
                cancellationToken);

            int startedCount = 0;

            foreach (var session in dueSessions)
            {
                if (!session.StartIfDue(utcNow))
                {
                    continue;
                }

                try
                {
                    bool started = await _examSessionRepository.TryStartSessionAsync(
                        session.Id,
                        utcNow,
                        cancellationToken);

                    if (!started)
                    {
                        continue;
                    }

                    startedCount++;

                    _logger.LogInformation(
                        "Exam session {ExamSessionId} ('{Title}') transitioned from Scheduled to Active.",
                        session.Id,
                        session.Title);

                    await _publisher.Publish(
                        new ExamSessionStartedNotification(session.Id),
                        cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to auto-start due exam session {ExamSessionId}.",
                        session.Id);
                }
            }

            return Result.Success(startedCount);
        }
    }
}
