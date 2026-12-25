using API.Controllers;
using Api.UnitTests.Common;
using Application.ClassroomCommandsAndQueries.Commands.CreateClassroom;
using Application.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Api.UnitTests.Controllers;

[Collection(MapsterCollection.Name)]
public class ClassRoomControllerTests
{
    public ClassRoomControllerTests(MapsterTestFixture _) { }

    [Fact]
    public async Task CreateClassroom_ReturnsCreatedOrBadRequest()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = new ClassRoomController(mediator);
        var cmd = new CreateClassroomCommand("Hall A", 10);

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Success(Guid.NewGuid()));
        (await controller.CreateClassroom(cmd, CancellationToken.None)).Should().BeOfType<CreatedResult>();

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Failure<Guid>(Error.Create("E", "M")));
        (await controller.CreateClassroom(cmd, CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task AddSeatsToClassroom_Returns201Or404Or400()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = new ClassRoomController(mediator);
        var classroomId = Guid.NewGuid();
        var seats = new List<SeatDto> { new(0, 0, 1) };

        mediator.Send(Arg.Any<AddSeatsToClassroomCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(new List<Guid> { Guid.NewGuid() }));
        (await controller.AddSeatsToClassroom(classroomId, seats, CancellationToken.None)).Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status201Created);

        mediator.Send(Arg.Any<AddSeatsToClassroomCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Failure<List<Guid>>(Error.Create("Classroom.NotFound", "nf")));
        (await controller.AddSeatsToClassroom(classroomId, seats, CancellationToken.None)).Should().BeOfType<NotFoundObjectResult>();

        mediator.Send(Arg.Any<AddSeatsToClassroomCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Failure<List<Guid>>(Error.Create("Other", "bad")));
        (await controller.AddSeatsToClassroom(classroomId, seats, CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
    }
}
