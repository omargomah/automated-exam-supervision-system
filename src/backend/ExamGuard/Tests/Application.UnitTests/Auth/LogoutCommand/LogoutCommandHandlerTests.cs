using Application.Auth.LogoutCommand;
using Application.IServices;
using NSubstitute;

namespace Application.UnitTests.Auth.LogoutCommand;

public class LogoutCommandHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToIdentityServiceWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var identity = Substitute.For<IIdentityService>();

        await new LogoutCommandHandler(identity)
            .Handle(new Application.Auth.LogoutCommand.LogoutCommand("rt"), cts.Token);

        await identity.Received(1).LogoutAsync("rt", cts.Token);
    }
}
