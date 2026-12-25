using Application.Auth.ResetPasswordCommand;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Auth.ResetPasswordCommand;

public class ResetPasswordCommandValidatorTests
{
    private readonly ResetPasswordCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        _validator.TestValidate(new Application.Auth.ResetPasswordCommand.ResetPasswordCommand("uid", "tok", "123456", "123456"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_InvalidFields_ReportsErrors()
    {
        var result = _validator.TestValidate(new Application.Auth.ResetPasswordCommand.ResetPasswordCommand("", "", "123", "456"));
        result.ShouldHaveValidationErrorFor(x => x.UserId);
        result.ShouldHaveValidationErrorFor(x => x.Token);
        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmNewPassword);
    }
}
