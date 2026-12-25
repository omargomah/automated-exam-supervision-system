using Application.Auth.LoginUserCommand;
using Application.Auth.RefreshTokenCommand;
using Application.IServices;
using Domain.Shared;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.Auth.RefreshTokenCommand;

public class RefreshTokenCommandHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToIdentityServiceWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var identity = Substitute.For<IIdentityService>();
        var expected = Result.Success(new LoginResponse("rt2", "at2"));
        identity.RefreshTokenAsync("rt1", cts.Token).Returns(expected);

        var result = await new RefreshTokenCommandHandler(identity)
            .Handle(new Application.Auth.RefreshTokenCommand.RefreshTokenCommand("rt1"), cts.Token);

        result.Should().BeSameAs(expected);
    }
}
