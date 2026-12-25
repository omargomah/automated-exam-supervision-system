using Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert;
using Domain.Enums;
using FluentValidation.TestHelper;

namespace Application.UnitTests.AlertCommandsAndQueries.Commands.CreateTelemetryAlert;

public class CreateTelemetryAlertCommandValidatorTests
{
    private readonly CreateTelemetryAlertCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        var cmd = new CreateTelemetryAlertCommand(Guid.NewGuid(), Guid.NewGuid(), TelemetryAlertType.RfSpike, 100m, 3.3m, 0m, true, 0, null);
        _validator.TestValidate(cmd).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_OutOfRangeFields_ReportsErrors()
    {
        var cmd = new CreateTelemetryAlertCommand(Guid.Empty, Guid.Empty, (TelemetryAlertType)999, -0.1m, 3.4m, -0.1m, false, -1, -1);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(x => x.DeviceId);
        result.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
        result.ShouldHaveValidationErrorFor(x => x.TelemetryAlertType);
        result.ShouldHaveValidationErrorFor(x => x.ConfidenceScore);
        result.ShouldHaveValidationErrorFor(x => x.RfLevel);
        result.ShouldHaveValidationErrorFor(x => x.SoundLevel);
        result.ShouldHaveValidationErrorFor(x => x.BleDeviceCount);
        result.ShouldHaveValidationErrorFor(x => x.SuspiciousApCount);
    }
}
