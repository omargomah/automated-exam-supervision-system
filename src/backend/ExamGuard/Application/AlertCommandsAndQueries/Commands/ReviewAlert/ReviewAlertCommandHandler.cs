using Application.Notifications.AlertStatusChanged;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;

namespace Application.AlertCommandsAndQueries.Commands.ReviewAlert
{
    public sealed class ReviewAlertCommandHandler : IRequestHandler<ReviewAlertCommand, Result>
    {
        private readonly IAlertEventRepository _alertEventRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;

        public ReviewAlertCommandHandler(
            IAlertEventRepository alertEventRepository,
            IUnitOfWork unitOfWork,
            IPublisher publisher)
        {
            _alertEventRepository = alertEventRepository;
            _unitOfWork = unitOfWork;
            _publisher = publisher;
        }

        public async Task<Result> Handle(ReviewAlertCommand request, CancellationToken cancellationToken)
        {
            var alert = await _alertEventRepository.GetAsync(request.AlertId, cancellationToken);
            if (alert is null)
            {
                return Result.Failure(Error.Create("ReviewAlert.NotFound", "Alert not found."));
            }

            var reviewResult = alert.Review(request.ReviewerId, request.Status, request.ReviewerNote);
            if (reviewResult.IsFail)
            {
                return reviewResult;
            }

            _alertEventRepository.Update(alert);

            if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
            {
                return Result.Failure(Error.Create("ReviewAlert.SaveFailed", "Failed to save alert review."));
            }

            // Publish only after SaveChangesAsync succeeds
            await _publisher.Publish(
                new AlertStatusChangedNotification(
                    alert.Id,
                    alert.ExamSessionId,
                    alert.Status,
                    alert.ReviewedById,
                    alert.ReviewedAt),
                cancellationToken);

            return Result.Success();
        }
    }
}
