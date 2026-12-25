using Application.Auth.LoginUserCommand;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Auth.LoginUserCommand;

public class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        _validator.TestValidate(new LoginCommand("a@b.com", "Pass123!")).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_InvalidEmailOrEmptyPassword_ReportsErrors()
    {
        var result = _validator.TestValidate(new LoginCommand("not-email", ""));
        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}
