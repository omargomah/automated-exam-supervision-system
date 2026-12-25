using Application.Auth.ConfirmEmailCommand;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Auth.ConfirmEmailCommand;

public class ConfirmEmailCommandValidatorTests
{
    private readonly ConfirmEmailCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        _validator.TestValidate(new Application.Auth.ConfirmEmailCommand.ConfirmEmailCommand("uid", "tok"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyFields_ReportsErrors()
    {
        var result = _validator.TestValidate(new Application.Auth.ConfirmEmailCommand.ConfirmEmailCommand("", " "));
        result.ShouldHaveValidationErrorFor(x => x.userId);
        result.ShouldHaveValidationErrorFor(x => x.token);
    }
}
