using Domain.Shared;
using FluentValidation;

namespace Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry
{
    public sealed class IngestTelemetryCommandValidator : AbstractValidator<IngestTelemetryCommand>
    {
        public IngestTelemetryCommandValidator()
        {
            RuleFor(x => x.DeviceId)
                .NotEmpty().WithMessage("Device ID is required.");

            RuleFor(x => x.HashKey)
                .NotEmpty().WithMessage("Hash key is required.");

            RuleFor(x => x.SoundLevel)
                .Must(BeFinite).WithMessage("Sound level must be a finite number.")
                .InclusiveBetween((double)Constants.TelemetryAlert.MinVoltage, (double)Constants.TelemetryAlert.MaxVoltage)
                .WithMessage($"Sound level must be between {Constants.TelemetryAlert.MinVoltage} and {Constants.TelemetryAlert.MaxVoltage} V.");

            RuleFor(x => x.SoundThreshold)
                .Must(BeFinite).WithMessage("Sound threshold must be a finite number.")
                .InclusiveBetween((double)Constants.TelemetryAlert.MinVoltage, (double)Constants.TelemetryAlert.MaxVoltage)
                .WithMessage($"Sound threshold must be between {Constants.TelemetryAlert.MinVoltage} and {Constants.TelemetryAlert.MaxVoltage} V.");

            RuleFor(x => x.SoundNoiseFloor)
                .Must(BeFinite).WithMessage("Sound noise floor must be a finite number.")
                .InclusiveBetween((double)Constants.TelemetryAlert.MinVoltage, (double)Constants.TelemetryAlert.MaxVoltage)
                .WithMessage($"Sound noise floor must be between {Constants.TelemetryAlert.MinVoltage} and {Constants.TelemetryAlert.MaxVoltage} V.");

            RuleFor(x => x.RfLevel)
                .Must(BeFinite).WithMessage("RF level must be a finite number.")
                .InclusiveBetween((double)Constants.TelemetryAlert.MinVoltage, (double)Constants.TelemetryAlert.MaxVoltage)
                .WithMessage($"RF level must be between {Constants.TelemetryAlert.MinVoltage} and {Constants.TelemetryAlert.MaxVoltage} V.");

            RuleFor(x => x.AcousticSpikeCount)
                .InclusiveBetween(Constants.TelemetryAlert.MinAcousticSpikeCount, Constants.TelemetryAlert.MaxAcousticSpikeCount)
                .WithMessage($"Acoustic spike count must be between {Constants.TelemetryAlert.MinAcousticSpikeCount} and {Constants.TelemetryAlert.MaxAcousticSpikeCount}.");

            RuleFor(x => x.BleDeviceCount)
                .GreaterThanOrEqualTo(0)
                .WithMessage("BLE device count cannot be negative.");

            RuleFor(x => x.SuspiciousApCount)
                .GreaterThanOrEqualTo(0)
                .WithMessage("Suspicious AP count cannot be negative.");

            RuleFor(x => x.WifiRssi)
                .InclusiveBetween(Constants.TelemetryAlert.MinWifiRssi, Constants.TelemetryAlert.MaxWifiRssi)
                .WithMessage($"Wi-Fi RSSI must be between {Constants.TelemetryAlert.MinWifiRssi} and {Constants.TelemetryAlert.MaxWifiRssi} dBm.");
        }

        private static bool BeFinite(double value) => double.IsFinite(value);
    }
}
