using API.Controllers;
using API.Requests;
using Api.UnitTests.Common;
using Application.Auth.CreateUserCommand;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Api.UnitTests.Controllers;

[Collection(MapsterCollection.Name)]
public class SupervisorControllerTests
{
    public SupervisorControllerTests(MapsterTestFixture _) { }

    [Fact]
    public async Task CreateUser_SetsSupervisorRoleAndReturnsOkOrBadRequest()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = new SupervisorController(mediator);
        var dto = new CreateUserDto("s@examguard.local", "Sara", "Ali", "Pass1234!", "Pass1234!");

        mediator.Send(Arg.Is<CreateUserCommand>(c => c.UserRole == UserRole.Supervisor), Arg.Any<CancellationToken>())
            .Returns(Result.Success(new CreateUserCommandResponse("s@examguard.local", "Sara", "Ali", UserRole.Supervisor)));
        (await controller.CreateUser(dto, CancellationToken.None)).Result.Should().BeOfType<OkObjectResult>();

        mediator.Send(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<CreateUserCommandResponse>(Error.Create("E", "M")));
        (await controller.CreateUser(dto, CancellationToken.None)).Result.Should().BeOfType<BadRequestObjectResult>();
    }
}
