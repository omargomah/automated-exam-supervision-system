using Application.Auth.LoginUserCommand;
using Application.IServices;
using Domain.Shared;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.Auth.LoginUserCommand;

public class LoginCommandHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToIdentityServiceAndReturnsResult()
    {
        using var cts = new CancellationTokenSource();
        var identity = Substitute.For<IIdentityService>();
        var command = new LoginCommand("a@b.com", "Pass123!");
        var expected = Result.Success(new LoginResponse("rt", "at"));
        identity.LoginUserAsync(command, cts.Token).Returns(expected);

        var result = await new LoginCommandHandler(identity).Handle(command, cts.Token);

        result.Should().BeSameAs(expected);
        await identity.Received(1).LoginUserAsync(command, cts.Token);
    }
}
