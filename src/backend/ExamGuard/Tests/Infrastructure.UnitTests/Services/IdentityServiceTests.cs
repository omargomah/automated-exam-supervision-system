using Application.Auth.ConfirmEmailCommand;
using Application.Auth.LoginUserCommand;
using Application.Auth.ResetPasswordCommand;
using Application.Auth.SendConfirmEmailCommand;
using Application.IServices;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using Infrastructure.Identity;
using Infrastructure.Options;
using Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Infrastructure.UnitTests.Services;

public class IdentityServiceTests
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IEmailService _emailService = Substitute.For<IEmailService>();
    private readonly IRefreshTokenRepository _refreshTokenRepo = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IConfiguration _configuration;
    private readonly IOptionsSnapshot<JwtOptions> _jwtOptions = Substitute.For<IOptionsSnapshot<JwtOptions>>();

    public IdentityServiceTests()
    {
        var store = Substitute.For<IUserStore<AppUser>>();
        _userManager = Substitute.For<UserManager<AppUser>>(
            store,
            Microsoft.Extensions.Options.Options.Create(new IdentityOptions { SignIn = new SignInOptions { RequireConfirmedEmail = true } }),
            Substitute.For<IPasswordHasher<AppUser>>(),
            Array.Empty<IUserValidator<AppUser>>(),
            Array.Empty<IPasswordValidator<AppUser>>(),
            Substitute.For<ILookupNormalizer>(),
            new IdentityErrorDescriber(),
            Substitute.For<IServiceProvider>(),
            Substitute.For<ILogger<UserManager<AppUser>>>());

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppUrl"] = "https://api.examguard.local",
                ["FrontUrl"] = "https://app.examguard.local"
            })
            .Build();

        _jwtOptions.Value.Returns(new JwtOptions
        {
            Issuer = "ExamGuard",
            Audience = "ExamGuardClients",
            SecretKey = "super-secret-signing-key-with-at-least-32-bytes!",
            AccessTokenExpireAfterMinutes = 15,
            RefreshTokenExpireAfterDays = 7
        });
    }

    private IdentityService CreateService() => new(
        _userManager,
        _configuration,
        _emailService,
        _jwtOptions,
        NullLogger<IdentityService>.Instance,
        _refreshTokenRepo,
        _unitOfWork);

    private static AppUser CreateUser(string email = "user@examguard.local") => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        UserName = email
    };

    [Fact]
    public async Task CheckEmailIsUniqueAsync_ReturnsTrueWhenMissingAndFalseWhenExists()
    {
        _userManager.FindByEmailAsync("free@examguard.local").Returns((AppUser?)null);
        _userManager.FindByEmailAsync("taken@examguard.local").Returns(CreateUser("taken@examguard.local"));

        var svc = CreateService();
        (await svc.CheckEmailIsUniqueAsync("free@examguard.local", CancellationToken.None)).Should().BeTrue();
        (await svc.CheckEmailIsUniqueAsync("taken@examguard.local", CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAppUserAsync_WhenMissing_ReturnsNotFound_WhenSucceeded_ReturnsSuccess()
    {
        var user = CreateUser();
        _userManager.FindByIdAsync("missing").Returns((AppUser?)null);
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);
        _userManager.DeleteAsync(user).Returns(IdentityResult.Success);

        var svc = CreateService();
        (await svc.DeleteAppUserAsync("missing", CancellationToken.None)).Error!.Code.Should().Be("User.NotFound");
        (await svc.DeleteAppUserAsync(user.Id.ToString(), CancellationToken.None)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task RegisterAsync_WhenRoleAssignmentFails_DeletesUserAndReturnsFailure()
    {
        _userManager.CreateAsync(Arg.Any<AppUser>(), "Pass1234!").Returns(IdentityResult.Success);
        _userManager.AddToRoleAsync(Arg.Any<AppUser>(), nameof(UserRole.Proctor))
            .Returns(IdentityResult.Failed(new IdentityError { Description = "role error" }));
        _userManager.FindByIdAsync(Arg.Any<string>()).Returns(CreateUser());
        _userManager.DeleteAsync(Arg.Any<AppUser>()).Returns(IdentityResult.Success);

        var result = await CreateService().RegisterAsync("p@examguard.local", "Pass1234!", UserRole.Proctor, CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("User.RegistrationFailed");
        await _emailService.DidNotReceiveWithAnyArgs().SendConfirmEmailAsync(default!, default!, default);
    }

    [Fact]
    public async Task RegisterAsync_WhenValid_SendsConfirmationEmailAndReturnsId()
    {
        _userManager.CreateAsync(Arg.Any<AppUser>(), "Pass1234!").Returns(IdentityResult.Success);
        _userManager.AddToRoleAsync(Arg.Any<AppUser>(), nameof(UserRole.Proctor)).Returns(IdentityResult.Success);
        _userManager.GenerateEmailConfirmationTokenAsync(Arg.Any<AppUser>()).Returns("tok+1");

        var result = await CreateService().RegisterAsync("p@examguard.local", "Pass1234!", UserRole.Proctor, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _emailService.Received(1).SendConfirmEmailAsync(
            "p@examguard.local",
            Arg.Is<string>(u => u.Contains("https://api.examguard.local/Auth/confirm-email")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginUserAsync_WhenConfirmedAndValid_ReturnsTokens()
    {
        var user = CreateUser();
        _userManager.FindByEmailAsync(user.Email!).Returns(user);
        _userManager.CheckPasswordAsync(user, "Pass1234!").Returns(true);
        _userManager.IsEmailConfirmedAsync(user).Returns(true);
        _userManager.GetRolesAsync(user).Returns([nameof(UserRole.Proctor)]);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var result = await CreateService().LoginUserAsync(new LoginCommand(user.Email!, "Pass1234!"));

        result.IsSuccess.Should().BeTrue();
        result.Value!.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenNotFound_ReturnsRefreshTokenNotFound()
    {
        _refreshTokenRepo.GetRefreshTokenAsync("missing", Arg.Any<CancellationToken>()).Returns((RefreshToken?)null);

        var result = await CreateService().RefreshTokenAsync("missing", CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("User.RefreshTokenNotFound");
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenActive_RotatesAndReturnsNewTokens()
    {
        var user = CreateUser();
        var active = RefreshToken.Create(user.Id, DateTime.UtcNow.AddDays(1));
        _refreshTokenRepo.GetRefreshTokenAsync(active.Token, Arg.Any<CancellationToken>()).Returns(active);
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);
        _userManager.GetRolesAsync(user).Returns([nameof(UserRole.Proctor)]);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var result = await CreateService().RefreshTokenAsync(active.Token, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        active.RevokedOn.Should().NotBeNull();
        result.Value!.RefreshToken.Should().NotBe(active.Token);
        await _emailService.DidNotReceiveWithAnyArgs().SendWarningEmailThatRefreshTokenStealAsync(default!, default);
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenNormallyExpired_ReturnsExpiredWithoutTheftWarning()
    {
        var user = CreateUser();
        var expired = RefreshToken.Create(user.Id, DateTime.UtcNow.AddMinutes(-5));
        _refreshTokenRepo.GetRefreshTokenAsync(expired.Token, Arg.Any<CancellationToken>()).Returns(expired);
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);

        var result = await CreateService().RefreshTokenAsync(expired.Token, CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("User.RefreshTokenExpired");
        await _emailService.DidNotReceiveWithAnyArgs().SendWarningEmailThatRefreshTokenStealAsync(default!, default);
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenRevokedNotExpired_SendsTheftWarningAndReturnsRevoked()
    {
        var user = CreateUser();
        var revoked = RefreshToken.Create(user.Id, DateTime.UtcNow.AddDays(1));
        revoked.Revoke();
        _refreshTokenRepo.GetRefreshTokenAsync(revoked.Token, Arg.Any<CancellationToken>()).Returns(revoked);
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);

        var result = await CreateService().RefreshTokenAsync(revoked.Token, CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("User.RefreshTokenRevoked");
        await _emailService.Received(1).SendWarningEmailThatRefreshTokenStealAsync(user.Email!, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenRevokedAndExpired_SendsTheftWarningAndReturnsRevoked()
    {
        var user = CreateUser();
        var revokedExpired = RefreshToken.Create(user.Id, DateTime.UtcNow.AddMinutes(-5));
        revokedExpired.Revoke();
        _refreshTokenRepo.GetRefreshTokenAsync(revokedExpired.Token, Arg.Any<CancellationToken>()).Returns(revokedExpired);
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);

        var result = await CreateService().RefreshTokenAsync(revokedExpired.Token, CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("User.RefreshTokenRevoked");
        await _emailService.Received(1).SendWarningEmailThatRefreshTokenStealAsync(user.Email!, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConfirmResetSendAndLogout_BehaveCorrectly()
    {
        var user = CreateUser();
        _userManager.FindByIdAsync(user.Id.ToString()).Returns(user);
        _userManager.FindByEmailAsync(user.Email!).Returns(user);
        _userManager.ConfirmEmailAsync(user, "tok").Returns(IdentityResult.Success);
        _userManager.GenerateEmailConfirmationTokenAsync(user).Returns("ctok");
        _userManager.GeneratePasswordResetTokenAsync(user).Returns("rtok");
        _userManager.ResetPasswordAsync(user, "rtok", "New1234!").Returns(IdentityResult.Success);
        var rt = RefreshToken.Create(user.Id, DateTime.UtcNow.AddDays(1));
        _refreshTokenRepo.GetRefreshTokenAsync(rt.Token, Arg.Any<CancellationToken>()).Returns(rt);

        var svc = CreateService();
        (await svc.ConfirmEmailAsync(new ConfirmEmailCommand("tok", user.Id.ToString()))).IsSuccess.Should().BeTrue();
        await svc.SendConfirmEmailAsync(new SendConfirmEmailCommand(user.Email!), CancellationToken.None);
        await svc.SendResetPasswordEmailAsync(user.Email!, CancellationToken.None);
        (await svc.ResetPasswordAsync(new ResetPasswordCommand(user.Id.ToString(), "rtok", "New1234!", "New1234!"), CancellationToken.None)).IsSuccess.Should().BeTrue();
        await _refreshTokenRepo.Received(1).DeleteRefreshTokensByUserIdAsync(user.Id, Arg.Any<CancellationToken>());

        await svc.LogoutAsync(rt.Token, CancellationToken.None);
        rt.RevokedOn.Should().NotBeNull();
    }
}
