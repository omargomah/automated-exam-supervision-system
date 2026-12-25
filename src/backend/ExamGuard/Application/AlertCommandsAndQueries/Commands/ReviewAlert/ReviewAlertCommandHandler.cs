using Application.IServices;
using Application.Notifications.AlertStatusChanged;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.AlertCommandsAndQueries.Commands.ReviewAlert
{
    public sealed class ReviewAlertCommandHandler : IRequestHandler<ReviewAlertCommand, Result>
    {
        private readonly IAlertEventRepository _alertEventRepository;
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;
        private readonly IEmailService _emailService;
        private readonly ILogger<ReviewAlertCommandHandler> _logger;

        public ReviewAlertCommandHandler(
            IAlertEventRepository alertEventRepository,
            IExamSessionRepository examSessionRepository,
            IUnitOfWork unitOfWork,
            IPublisher publisher,
            IEmailService emailService,
            ILogger<ReviewAlertCommandHandler> logger)
        {
            _alertEventRepository = alertEventRepository;
            _examSessionRepository = examSessionRepository;
            _unitOfWork = unitOfWork;
            _publisher = publisher;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<Result> Handle(ReviewAlertCommand request, CancellationToken cancellationToken)
        {
            // Get the alert from database
            AlertEvent alert = (await _alertEventRepository.GetAsync(request.AlertId, cancellationToken))!;

            // Capture previous status before changing it
            var previousStatus = alert.Status;

            // update the alert status and reviewer information
            var reviewResult = alert.Review(request.ReviewerId, request.Status, request.ReviewerNote);
            if (reviewResult.IsFail)
                return reviewResult;

            _alertEventRepository.Update(alert);

            int savedChanges;
            try
            {
                savedChanges = await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return Result.Failure(Error.Create("ReviewAlert.AlreadyReviewed", "This alert was already reviewed."));
            }

            if (savedChanges == 0)
                return Result.Failure(Error.Create("ReviewAlert.SaveFailed", "Failed to save alert review."));

            // Publish only after SaveChangesAsync succeeds
            await _publisher.Publish(
                new AlertStatusChangedNotification(
                    alert.Id,
                    alert.ExamSessionId,
                    previousStatus,
                    alert.Status,
                    alert.ReviewedById,
                    alert.ReviewedAt),
                cancellationToken);

            // If the alert is rejected, we don't need to send an email notification to the classroom staff
            if (request.Status == Domain.Enums.AlertStatus.Rejected)
                return Result.Success();

            // Send email notification to the classroom staff if email is configured
            var examSession = await _examSessionRepository.GetWithDetailsAsync(alert.ExamSessionId, cancellationToken);

            if (examSession is not null && !string.IsNullOrWhiteSpace(examSession.ClassroomStaffEmail))
            {
                try
                {
                    await _emailService.SendAlertReviewEmailAsync(
                        examSession.ClassroomStaffEmail,
                        alert.Id,
                        examSession.Title,
                        examSession.Classroom?.Name ?? string.Empty,
                        alert.Status,
                        alert.ReviewerNote,
                        alert.ReviewedAt!.Value,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to send alert review email to {ClassroomStaffEmail} for alert {AlertId} in exam session {ExamSessionId}.",
                        examSession.ClassroomStaffEmail,
                        alert.Id,
                        alert.ExamSessionId);
                }
            }
            else
            {
                _logger.LogWarning(
                    "Skipped sending alert review email for alert {AlertId}: ExamSession {ExamSessionId} has no ClassroomStaffEmail configured.",
                    alert.Id,
                    alert.ExamSessionId);
            }

            return Result.Success();
        }
    }
}
