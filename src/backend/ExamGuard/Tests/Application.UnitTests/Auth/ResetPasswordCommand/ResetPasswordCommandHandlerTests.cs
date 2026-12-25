using Application.Auth.ResetPasswordCommand;
using Application.IServices;
using Domain.Shared;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.Auth.ResetPasswordCommand;

public class ResetPasswordCommandHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToIdentityServiceWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var identity = Substitute.For<IIdentityService>();
        var command = new Application.Auth.ResetPasswordCommand.ResetPasswordCommand("u1", "tok", "New1!", "New1!");
        var expected = Result.Success();
        identity.ResetPasswordAsync(command, cts.Token).Returns(expected);

        var result = await new ResetPasswordCommandHandler(identity).Handle(command, cts.Token);

        result.Should().BeSameAs(expected);
    }
}
