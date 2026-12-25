using Application.Auth.CreateUserCommand;
using Application.IServices;
using Domain.Enums;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.Auth.CreateUserCommand;

public class CreateUserCommandValidatorTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();

    [Fact]
    public async Task Validate_ValidProctorCommand_HasNoErrors()
    {
        _identity.CheckEmailIsUniqueAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(true);
        var cmd = new Application.Auth.CreateUserCommand.CreateUserCommand("a@b.com", "Omar", "Gomaa", UserRole.Proctor, "Pass1234!", "Pass1234!");
        (await new CreateUserCommandValidator(_identity).TestValidateAsync(cmd)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_ExamAdminOrDuplicateEmailOrMismatch_ReportsErrors()
    {
        _identity.CheckEmailIsUniqueAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var cmd = new Application.Auth.CreateUserCommand.CreateUserCommand("a@b.com", "", "", UserRole.ExamAdmin, "short", "different");
        var result = await new CreateUserCommandValidator(_identity).TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.FName);
        result.ShouldHaveValidationErrorFor(x => x.LName);
        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.UserRole);
        result.ShouldHaveValidationErrorFor(x => x.Password);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }
}
