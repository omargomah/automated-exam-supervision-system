using Domain.Shared;
using FluentValidation;

namespace Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert
{
    public sealed class CreateTelemetryAlertCommandValidator : AbstractValidator<CreateTelemetryAlertCommand>
    {
        public CreateTelemetryAlertCommandValidator()
        {
            RuleFor(x => x.DeviceId)
                .NotEmpty().WithMessage("Device ID is required.");

            RuleFor(x => x.ExamSessionId)
                .NotEmpty().WithMessage("Exam session ID is required.");

            RuleFor(x => x.TelemetryAlertType)
                .IsInEnum().WithMessage("Invalid telemetry alert type.");

            RuleFor(x => x.ConfidenceScore)
                .InclusiveBetween(Constants.AlertEvent.MinConfidenceScore, Constants.AlertEvent.MaxConfidenceScore)
                .WithMessage($"Confidence score must be between {Constants.AlertEvent.MinConfidenceScore} and {Constants.AlertEvent.MaxConfidenceScore}.");

            RuleFor(x => x.RfLevel)
                .InclusiveBetween(Constants.TelemetryAlert.MinVoltage, Constants.TelemetryAlert.MaxVoltage)
                .WithMessage($"RF level must be between {Constants.TelemetryAlert.MinVoltage} and {Constants.TelemetryAlert.MaxVoltage} V.");

            RuleFor(x => x.SoundLevel)
                .InclusiveBetween(Constants.TelemetryAlert.MinVoltage, Constants.TelemetryAlert.MaxVoltage)
                .WithMessage($"Sound level must be between {Constants.TelemetryAlert.MinVoltage} and {Constants.TelemetryAlert.MaxVoltage} V.");

            RuleFor(x => x.BleDeviceCount)
                .GreaterThanOrEqualTo(0)
                .When(x => x.BleDeviceCount.HasValue)
                .WithMessage("BLE device count cannot be negative.");

            RuleFor(x => x.SuspiciousApCount)
                .GreaterThanOrEqualTo(0)
                .When(x => x.SuspiciousApCount.HasValue)
                .WithMessage("Suspicious AP count cannot be negative.");
        }
    }
}
