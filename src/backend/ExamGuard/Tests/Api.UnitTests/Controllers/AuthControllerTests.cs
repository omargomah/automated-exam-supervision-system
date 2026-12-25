using API.Controllers;
using Application.Auth.ConfirmEmailCommand;
using Application.Auth.LoginUserCommand;
using Application.Auth.RefreshTokenCommand;
using Application.Auth.RegisterExamAdminCommand;
using Domain.Shared;
using FluentAssertions;
using Infrastructure.Options;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Api.UnitTests.Controllers;

public class AuthControllerTests
{
    private static AuthController CreateController(IMediator mediator)
    {
        var opts = Substitute.For<IOptionsSnapshot<JwtOptions>>();
        opts.Value.Returns(new JwtOptions { RefreshTokenExpireAfterDays = 7 });
        var controller = new AuthController(mediator, opts)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return controller;
    }

    [Fact]
    public async Task RegisterExamAdmin_ReturnsOkOrBadRequest()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = CreateController(mediator);
        var cmd = new RegisterExamAdminCommand("A", "B", "a@b.com", "Pass1234!", "Pass1234!");

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Success());
        (await controller.RegisterExamAdmin(cmd, CancellationToken.None)).Result.Should().BeOfType<OkObjectResult>();

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Failure(Error.Create("E", "M")));
        (await controller.RegisterExamAdmin(cmd, CancellationToken.None)).Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Login_WhenSuccess_SetsCookieAndReturnsOk_WhenFail_ReturnsUnauthorized()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = CreateController(mediator);
        var cmd = new LoginCommand("a@b.com", "Pass1234!");

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Failure<LoginResponse>(Error.Create("E", "M")));
        (await controller.Login(cmd, CancellationToken.None)).Result.Should().BeOfType<UnauthorizedObjectResult>();

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Success(new LoginResponse("rt-val", "at-val")));
        var ok = await controller.Login(cmd, CancellationToken.None);
        ok.Result.Should().BeOfType<OkObjectResult>();
        controller.Response.Headers.SetCookie.ToString().Should().Contain("refreshToken=rt-val");
    }

    [Fact]
    public async Task Refresh_WhenMissingCookie_ReturnsUnauthorized()
    {
        var mediator = Substitute.For<IMediator>();
        var result = await CreateController(mediator).Refresh();

        result.Result.Should().BeOfType<UnauthorizedResult>();
        await mediator.DidNotReceiveWithAnyArgs().Send(default(RefreshTokenCommand)!, default);
    }

    [Fact]
    public async Task ConfirmEmail_ReturnsHtml200OnSuccessAnd400OnFailure()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = CreateController(mediator);
        var cmd = new ConfirmEmailCommand("u1", "tok");

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Success());
        var ok = (await controller.ConfirmEmail(cmd, CancellationToken.None)).Should().BeOfType<ContentResult>().Subject;
        ok.StatusCode.Should().Be(StatusCodes.Status200OK);
        ok.ContentType.Should().Contain("text/html");

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Failure(Error.Create("User.ConfirmEmailFailed", "bad")));
        var bad = (await controller.ConfirmEmail(cmd, CancellationToken.None)).Should().BeOfType<ContentResult>().Subject;
        bad.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        bad.Content.Should().Contain("User.ConfirmEmailFailed");
    }
}
