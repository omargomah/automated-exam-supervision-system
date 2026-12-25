using Application.Auth.RegisterExamAdminCommand;
using Application.IServices;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.Auth.RegisterExamAdminCommand;

public class RegisterExamAdminCommandValidatorTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();

    [Fact]
    public async Task Validate_ValidCommand_HasNoErrors()
    {
        _identity.CheckEmailIsUniqueAsync("admin@b.com", Arg.Any<CancellationToken>()).Returns(true);
        var cmd = new Application.Auth.RegisterExamAdminCommand.RegisterExamAdminCommand("Admin", "User", "admin@b.com", "Pass1234!", "Pass1234!");
        (await new RegisterExamAdminCommandValidator(_identity).TestValidateAsync(cmd)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_InvalidFields_ReportsErrors()
    {
        _identity.CheckEmailIsUniqueAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var cmd = new Application.Auth.RegisterExamAdminCommand.RegisterExamAdminCommand("", "", "bad", "123", "456");
        var result = await new RegisterExamAdminCommandValidator(_identity).TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.FName);
        result.ShouldHaveValidationErrorFor(x => x.LName);
        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.Password);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }
}
