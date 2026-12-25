using Application.Auth.RegisterExamAdminCommand;
using Application.IServices;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.Auth.RegisterExamAdminCommand;

public class RegisterExamAdminCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly IApplicationUserRepository _userRepo = Substitute.For<IApplicationUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private RegisterExamAdminCommandHandler CreateHandler() => new(
        _identity, NullLogger<RegisterExamAdminCommandHandler>.Instance, _userRepo, _unitOfWork);

    private static Application.Auth.RegisterExamAdminCommand.RegisterExamAdminCommand ValidCommand() =>
        new("Admin", "User", "admin@examguard.local", "Pass123!", "Pass123!");

    [Fact]
    public async Task Handle_WhenIdentityRegisterFails_ReturnsFailureWithoutSaving()
    {
        var error = Error.Create("User.RegistrationFailed", "dup");
        _identity.RegisterAsync(Arg.Any<string>(), Arg.Any<string>(), UserRole.ExamAdmin, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<Guid>(error));

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error.Should().Be(error);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_DeletesIdentityUserAndReturnsFailureWithoutThrowing()
    {
        var userId = Guid.NewGuid();
        _identity.RegisterAsync(Arg.Any<string>(), Arg.Any<string>(), UserRole.ExamAdmin, Arg.Any<CancellationToken>())
            .Returns(Result.Success(userId));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);
        _identity.DeleteAppUserAsync(userId.ToString(), Arg.Any<CancellationToken>()).Returns(Result.Success());

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        await _identity.Received(1).DeleteAppUserAsync(userId.ToString(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAndReturnsSuccess()
    {
        var userId = Guid.NewGuid();
        _identity.RegisterAsync("admin@examguard.local", "Pass123!", UserRole.ExamAdmin, Arg.Any<CancellationToken>())
            .Returns(Result.Success(userId));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _userRepo.Received(1).AddAsync(Arg.Is<ApplicationUser>(u => u.Id == userId), Arg.Any<CancellationToken>());
    }
}
