using Application.AlertCommandsAndQueries.Commands.CreateCameraAlert;
using Domain.Enums;
using FluentValidation.TestHelper;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Commands.CreateCameraAlert;

public class CreateCameraAlertCommandValidatorTests
{
    private readonly CreateCameraAlertCommandValidator _validator = new();

    private static IFormFile FileWithLength(long length)
    {
        var f = Substitute.For<IFormFile>();
        f.Length.Returns(length);
        return f;
    }

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        var cmd = new CreateCameraAlertCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), VideoAlertType.LookingAway, 50m, FileWithLength(100));
        _validator.TestValidate(cmd).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_InvalidFields_ReportsErrors()
    {
        var cmd = new CreateCameraAlertCommand(Guid.Empty, Guid.Empty, Guid.Empty, (VideoAlertType)999, 100.1m, FileWithLength(0));
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(x => x.DeviceId);
        result.ShouldHaveValidationErrorFor(x => x.StudentId);
        result.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
        result.ShouldHaveValidationErrorFor(x => x.VideoAlertType);
        result.ShouldHaveValidationErrorFor(x => x.ConfidenceScore);
        result.ShouldHaveValidationErrorFor(x => x.Video);
    }
}
