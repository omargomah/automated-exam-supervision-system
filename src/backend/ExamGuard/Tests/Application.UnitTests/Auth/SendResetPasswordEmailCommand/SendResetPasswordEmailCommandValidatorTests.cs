using Application.Auth.SendResetPasswordEmailCommand;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Auth.SendResetPasswordEmailCommand;

public class SendResetPasswordEmailCommandValidatorTests
{
    private readonly SendResetPasswordEmailCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidEmail_HasNoErrors()
    {
        _validator.TestValidate(new Application.Auth.SendResetPasswordEmailCommand.SendResetPasswordEmailCommand("a@b.com"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void Validate_InvalidEmail_ReportsError(string email)
    {
        _validator.TestValidate(new Application.Auth.SendResetPasswordEmailCommand.SendResetPasswordEmailCommand(email))
            .ShouldHaveValidationErrorFor(x => x.Email);
    }
}
