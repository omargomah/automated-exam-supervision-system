using System.Security.Claims;
using API.Controllers;
using API.Requests;
using Api.UnitTests.Common;
using Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession;
using Application.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession;
using Application.ExamSessionCommandsAndQueries.Commands.CreateExamSession;
using Application.ExamSessionCommandsAndQueries.Queries.GetAllExamSessions;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Api.UnitTests.Controllers;

[Collection(MapsterCollection.Name)]
public class ExamSessionControllerTests
{
    public ExamSessionControllerTests(MapsterTestFixture _) { }

    private static ExamSessionController CreateController(IMediator mediator, Guid userId)
    {
        return new ExamSessionController(mediator)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())]))
                }
            }
        };
    }

    [Fact]
    public async Task CreateExamSession_ReturnsCreatedOrBadRequest()
    {
        var mediator = Substitute.For<IMediator>();
        var supId = Guid.NewGuid();
        var controller = CreateController(mediator, supId);
        var dto = new CreateExamSessionCommandDto("Math", DateTime.UtcNow, DateTime.UtcNow.AddHours(1), Guid.NewGuid(), "s@examguard.local");

        mediator.Send(Arg.Is<CreateExamSessionCommand>(c => c.SupervisorId == supId), Arg.Any<CancellationToken>()).Returns(Result.Success());
        (await controller.CreateExamSession(dto, CancellationToken.None)).Should().BeOfType<CreatedResult>();

        mediator.Send(Arg.Any<CreateExamSessionCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Failure(Error.Create("E", "M")));
        (await controller.CreateExamSession(dto, CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetAllAndActiveSessions_ReturnOk()
    {
        var mediator = Substitute.For<IMediator>();
        var proctorId = Guid.NewGuid();
        var controller = CreateController(mediator, proctorId);

        mediator.Send(Arg.Any<GetAllExamSessionsQuery>(), Arg.Any<CancellationToken>())
            .Returns(PaginateList<GetAllExamSessionsResponse>.CreateAsync([], 0, 1, 10));
        (await controller.GetAllExamSessions(new GetAllExamSessionsQuery(1, 10, null, null, null, null, null, false), CancellationToken.None))
            .Result.Should().BeOfType<OkObjectResult>();

        mediator.Send(Arg.Is<GetProctorActiveExamSessionsQuery>(q => q.ProctorId == proctorId), Arg.Any<CancellationToken>())
            .Returns(PaginateList<GetProctorActiveExamSessionsResponse>.CreateAsync([], 0, 1, 10));
        (await controller.GetMyActiveExamSessions(new GetProctorActiveExamSessionsRequest()))
            .Result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task AddStudentAndAddProctor_ReturnExpectedStatusCodes()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = CreateController(mediator, Guid.NewGuid());
        var sessionId = Guid.NewGuid();

        mediator.Send(Arg.Any<AddStudentToExamSessionCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(Guid.NewGuid()));
        (await controller.AddStudentToExamSession(sessionId, new AddStudentToExamSessionRequest(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None))
            .Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status201Created);

        mediator.Send(Arg.Any<AddProctorToExamSessionCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        (await controller.AddProctorToExamSession(sessionId, new AddProctorToExamSessionRequest(Guid.NewGuid()), CancellationToken.None))
            .Should().BeOfType<OkObjectResult>();
    }
}
