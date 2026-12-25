using Application.Auth.SendConfirmEmailCommand;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Auth.SendConfirmEmailCommand;

public class SendConfirmEmailCommandValidatorTests
{
    private readonly SendConfirmEmailCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidEmail_HasNoErrors()
    {
        _validator.TestValidate(new Application.Auth.SendConfirmEmailCommand.SendConfirmEmailCommand("a@b.com"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void Validate_InvalidEmail_ReportsError(string email)
    {
        _validator.TestValidate(new Application.Auth.SendConfirmEmailCommand.SendConfirmEmailCommand(email))
            .ShouldHaveValidationErrorFor(x => x.Email);
    }
}
