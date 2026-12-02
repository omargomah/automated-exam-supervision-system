using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentValidation;

namespace Application.AlertCommandsAndQueries.Commands.ReviewAlert
{
    public sealed class ReviewAlertCommandValidator : AbstractValidator<ReviewAlertCommand>
    {
        public ReviewAlertCommandValidator(IAlertEventRepository alertEventRepository)
        {
            RuleFor(x => x.AlertId)
                .NotEmpty()
                .MustAsync(alertEventRepository.IsAlertExistAndPending)
                .WithMessage("Alert not found or already reviewed.");


            RuleFor(x => x.ReviewerId)
                .NotEmpty().WithMessage("Reviewer ID is required.");

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Invalid alert status.")
                .NotEqual(AlertStatus.Pending).WithMessage("Review status cannot remain Pending.");

            RuleFor(x => x.ReviewerNote)
                .MaximumLength(Constants.AlertEvent.ReviewerNoteMaxLength)
                .WithMessage($"Reviewer note cannot exceed {Constants.AlertEvent.ReviewerNoteMaxLength} characters.")
                .When(x => !string.IsNullOrWhiteSpace(x.ReviewerNote));
        }
    }
}
