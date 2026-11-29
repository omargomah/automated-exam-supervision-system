using Domain.Shared;
using FluentValidation;

namespace Application.AlertCommandsAndQueries.Commands.CreateCameraAlert
{
    public sealed class CreateCameraAlertCommandValidator : AbstractValidator<CreateCameraAlertCommand>
    {
        public CreateCameraAlertCommandValidator()
        {
            RuleFor(x => x.DeviceId)
                .NotEmpty().WithMessage("Device ID is required.");

            RuleFor(x => x.StudentId)
                .NotEmpty().WithMessage("Student ID is required.");

            RuleFor(x => x.ExamSessionId)
                .NotEmpty().WithMessage("Exam session ID is required.");

            RuleFor(x => x.VideoAlertType)
                .IsInEnum().WithMessage("Invalid video alert type.");

            RuleFor(x => x.ConfidenceScore)
                .InclusiveBetween(Constants.AlertEvent.MinConfidenceScore, Constants.AlertEvent.MaxConfidenceScore)
                .WithMessage($"Confidence score must be between {Constants.AlertEvent.MinConfidenceScore} and {Constants.AlertEvent.MaxConfidenceScore}.");

            RuleFor(x => x.Video)
                .NotNull().WithMessage("Video is required.")
                .Must(file => file is not null && file.Length > 0)
                .WithMessage("Video cannot be empty.");
        }
    }
}
