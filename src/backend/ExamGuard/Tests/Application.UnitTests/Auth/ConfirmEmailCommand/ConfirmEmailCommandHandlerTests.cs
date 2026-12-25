using Application.Auth.ConfirmEmailCommand;
using Application.IServices;
using Domain.Shared;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.Auth.ConfirmEmailCommand;

public class ConfirmEmailCommandHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToIdentityServiceAndReturnsResult()
    {
        using var cts = new CancellationTokenSource();
        var identity = Substitute.For<IIdentityService>();
        var command = new Application.Auth.ConfirmEmailCommand.ConfirmEmailCommand("user-1", "tok");
        var expected = Result.Success();
        identity.ConfirmEmailAsync(command, cts.Token).Returns(expected);

        var result = await new ConfirmEmailCommandHandler(identity).Handle(command, cts.Token);

        result.Should().BeSameAs(expected);
        await identity.Received(1).ConfirmEmailAsync(command, cts.Token);
    }
}
