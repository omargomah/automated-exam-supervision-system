using Application.Auth.SendConfirmEmailCommand;
using Application.IServices;
using NSubstitute;

namespace Application.UnitTests.Auth.SendConfirmEmailCommand;

public class SendConfirmEmailHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToIdentityServiceWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var identity = Substitute.For<IIdentityService>();
        var command = new Application.Auth.SendConfirmEmailCommand.SendConfirmEmailCommand("a@b.com");

        await new SendConfirmEmailHandler(identity).Handle(command, cts.Token);

        await identity.Received(1).SendConfirmEmailAsync(command, cts.Token);
    }
}
