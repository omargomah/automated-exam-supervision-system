using Application.Notifications.ExamSessionCompleted;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.ExamSessionCommandsAndQueries.Commands.CompleteExpiredExamSessions
{
    public sealed class CompleteExpiredExamSessionsCommandHandler
        : IRequestHandler<CompleteExpiredExamSessionsCommand, Result<int>>
    {
        private const string SystemActor = "System";
        private const string AuditAction = "ExamSession.AutoCompleted";
        private const string AuditEntityName = nameof(ExamSession);

        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IAuditLogRepository _auditLogRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<CompleteExpiredExamSessionsCommandHandler> _logger;

        public CompleteExpiredExamSessionsCommandHandler(
            IExamSessionRepository examSessionRepository,
            IAuditLogRepository auditLogRepository,
            IUnitOfWork unitOfWork,
            IPublisher publisher,
            TimeProvider timeProvider,
            ILogger<CompleteExpiredExamSessionsCommandHandler> logger)
        {
            _examSessionRepository = examSessionRepository;
            _auditLogRepository = auditLogRepository;
            _unitOfWork = unitOfWork;
            _publisher = publisher;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<Result<int>> Handle(
            CompleteExpiredExamSessionsCommand request,
            CancellationToken cancellationToken)
        {
            DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

            var expiredSessions = await _examSessionRepository.GetExpiredActiveSessionsAsync(
                utcNow,
                cancellationToken);

            var completedSessions = new List<ExamSession>(expiredSessions.Count);
            var sessionsToNotify = new List<ExamSession>(expiredSessions.Count);

            foreach (var session in expiredSessions)
            {
                var previousStatus = session.Status;
                if (!session.CompleteIfExpired(utcNow))
                {
                    continue;
                }

                string details = previousStatus == ExamSessionStatus.Scheduled
                    ? $"Actor: {SystemActor}. Auto-completed after EndTime ({session.EndTime:O}) elapsed while Scheduled (never started)."
                    : $"Actor: {SystemActor}. Auto-completed after EndTime ({session.EndTime:O}) elapsed.";

                var auditResult = AuditLog.Create(
                    action: AuditAction,
                    entityName: AuditEntityName,
                    entityId: session.Id,
                    details: details,
                    applicationUserId: null);

                if (auditResult.IsFail)
                {
                    return Result.Failure<int>(auditResult.Error!);
                }

                await _auditLogRepository.AddAsync(auditResult.Value!, cancellationToken);
                completedSessions.Add(session);

                if (previousStatus is ExamSessionStatus.Active or ExamSessionStatus.Paused)
                {
                    sessionsToNotify.Add(session);
                }
            }

            if (completedSessions.Count == 0)
            {
                _logger.LogInformation("Exam session expiry check completed. 0 sessions expired.");
                return Result.Success(0);
            }

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Concurrency conflict while auto-completing expired exam sessions; another instance likely completed them first.");
                return Result.Success(0);
            }

            foreach (var session in sessionsToNotify)
            {
                await _publisher.Publish(
                    new ExamSessionCompletedNotification(session.Id, session.Title, utcNow),
                    cancellationToken);
            }

            _logger.LogInformation(
                "Exam session expiry check completed. {CompletedCount} session(s) marked as Completed.",
                completedSessions.Count);

            return Result.Success(completedSessions.Count);
        }
    }
}
