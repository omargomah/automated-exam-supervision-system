using API.Controllers;
using API.Requests;
using Api.UnitTests.Common;
using Application.Auth.CreateUserCommand;
using Application.ProctorCommandsAndQueries.Queries.GetAllProctors;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Api.UnitTests.Controllers;

[Collection(MapsterCollection.Name)]
public class ProctorControllerTests
{
    public ProctorControllerTests(MapsterTestFixture _) { }

    [Fact]
    public async Task CreateUser_SetsProctorRoleAndReturnsOkOrBadRequest()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = new ProctorController(mediator);
        var dto = new CreateUserDto("p@examguard.local", "Ali", "Nour", "Pass1234!", "Pass1234!");

        mediator.Send(Arg.Is<CreateUserCommand>(c => c.UserRole == UserRole.Proctor), Arg.Any<CancellationToken>())
            .Returns(Result.Success(new CreateUserCommandResponse("p@examguard.local", "Ali", "Nour", UserRole.Proctor)));
        (await controller.CreateUser(dto, CancellationToken.None)).Result.Should().BeOfType<OkObjectResult>();

        mediator.Send(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<CreateUserCommandResponse>(Error.Create("E", "M")));
        (await controller.CreateUser(dto, CancellationToken.None)).Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetAllProctors_ReturnsOk()
    {
        var mediator = Substitute.For<IMediator>();
        var page = PaginateList<GetAllProctorResponse>.CreateAsync([], 0, 1, 10);
        mediator.Send(Arg.Any<GetAllProctorQuery>(), Arg.Any<CancellationToken>()).Returns(page);

        (await new ProctorController(mediator).GetAllProctors(new GetAllProctorQuery(1, 10, null), CancellationToken.None))
            .Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(page);
    }
}
