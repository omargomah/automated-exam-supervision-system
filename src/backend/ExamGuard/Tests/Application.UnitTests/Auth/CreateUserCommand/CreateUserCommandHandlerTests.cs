using Application.Auth.CreateUserCommand;
using Application.IServices;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.Auth.CreateUserCommand;

[Collection(MapsterCollection.Name)]
public class CreateUserCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly IApplicationUserRepository _userRepo = Substitute.For<IApplicationUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    public CreateUserCommandHandlerTests(MapsterTestFixture _) { }

    private CreateUserCommandHandler CreateHandler() => new(
        _identity, NullLogger<CreateUserCommandHandler>.Instance, _userRepo, _unitOfWork);

    private static Application.Auth.CreateUserCommand.CreateUserCommand ValidCommand(string fName = "Omar", string lName = "Gomaa") =>
        new("omar@examguard.local", fName, lName, UserRole.Proctor, "Pass123!", "Pass123!");

    [Fact]
    public async Task Handle_WhenIdentityRegisterFails_ReturnsFailureWithoutSaving()
    {
        var error = Error.Create("User.RegistrationFailed", "dup");
        _identity.RegisterAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<UserRole>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<Guid>(error));

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error.Should().Be(error);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_DeletesIdentityUserAndReturnsFailure()
    {
        var userId = Guid.NewGuid();
        _identity.RegisterAsync(Arg.Any<string>(), Arg.Any<string>(), UserRole.Proctor, Arg.Any<CancellationToken>())
            .Returns(Result.Success(userId));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);
        _identity.DeleteAppUserAsync(userId.ToString(), Arg.Any<CancellationToken>()).Returns(Result.Success());

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("CreateUserCommandHandler");
        await _identity.Received(1).DeleteAppUserAsync(userId.ToString(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenDomainUserCreationFailsAndRollbackSucceeds_ReturnsFailureWithoutThrowing()
    {
        var userId = Guid.NewGuid();
        _identity.RegisterAsync(Arg.Any<string>(), Arg.Any<string>(), UserRole.Proctor, Arg.Any<CancellationToken>())
            .Returns(Result.Success(userId));
        _identity.DeleteAppUserAsync(userId.ToString(), Arg.Any<CancellationToken>()).Returns(Result.Success());

        var result = await CreateHandler().Handle(ValidCommand(fName: "   "), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ApplicationUser.FirstNameEmpty");
        await _identity.Received(1).DeleteAppUserAsync(userId.ToString(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAndReturnsMappedResponseWithRole()
    {
        var userId = Guid.NewGuid();
        _identity.RegisterAsync("omar@examguard.local", "Pass123!", UserRole.Proctor, Arg.Any<CancellationToken>())
            .Returns(Result.Success(userId));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Email.Should().Be("omar@examguard.local");
        result.Value.FName.Should().Be("Omar");
        result.Value.LName.Should().Be("Gomaa");
        result.Value.UserRole.Should().Be(UserRole.Proctor);
        await _userRepo.Received(1).AddAsync(Arg.Is<ApplicationUser>(u => u.Id == userId), Arg.Any<CancellationToken>());
    }
}
