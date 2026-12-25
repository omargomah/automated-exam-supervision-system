using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using FluentValidation.TestHelper;

namespace Application.UnitTests.TelemetryCommandsAndQueries.Commands.IngestTelemetry;

public class IngestTelemetryCommandValidatorTests
{
    private readonly IngestTelemetryCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        var cmd = new IngestTelemetryCommand(Guid.NewGuid().ToString(), "hash", 1.0, 0.5, 0.1, 0, 1.5, 0, 0, -50, "127.0.0.1");
        _validator.TestValidate(cmd).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_InvalidValuesAndNaN_ReportsErrors()
    {
        var cmd = new IngestTelemetryCommand("", "", double.NaN, 3.4, -0.1, 301, double.PositiveInfinity, -1, -1, -101, null);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(x => x.DeviceId);
        result.ShouldHaveValidationErrorFor(x => x.HashKey);
        result.ShouldHaveValidationErrorFor(x => x.SoundLevel);
        result.ShouldHaveValidationErrorFor(x => x.SoundThreshold);
        result.ShouldHaveValidationErrorFor(x => x.SoundNoiseFloor);
        result.ShouldHaveValidationErrorFor(x => x.RfLevel);
        result.ShouldHaveValidationErrorFor(x => x.AcousticSpikeCount);
        result.ShouldHaveValidationErrorFor(x => x.BleDeviceCount);
        result.ShouldHaveValidationErrorFor(x => x.SuspiciousApCount);
        result.ShouldHaveValidationErrorFor(x => x.WifiRssi);
    }
}
