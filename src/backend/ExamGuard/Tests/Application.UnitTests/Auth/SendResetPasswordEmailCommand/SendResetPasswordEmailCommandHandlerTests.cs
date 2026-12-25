using Application.Auth.SendResetPasswordEmailCommand;
using Application.IServices;
using NSubstitute;

namespace Application.UnitTests.Auth.SendResetPasswordEmailCommand;

public class SendResetPasswordEmailCommandHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToIdentityServiceWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var identity = Substitute.For<IIdentityService>();

        await new SendResetPasswordEmailCommandHandler(identity)
            .Handle(new Application.Auth.SendResetPasswordEmailCommand.SendResetPasswordEmailCommand("a@b.com"), cts.Token);

        await identity.Received(1).SendResetPasswordEmailAsync("a@b.com", cts.Token);
    }
}
