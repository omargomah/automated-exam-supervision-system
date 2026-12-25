using API.Controllers;
using Application.StudentCommandsAndQueries.Commands.CreateStudent;
using Application.StudentCommandsAndQueries.Queries.GetStudentsWithPagination;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Api.UnitTests.Controllers;

public class StudentsControllerTests
{
    [Fact]
    public async Task CreateStudent_ReturnsCreatedOrBadRequest()
    {
        var mediator = Substitute.For<IMediator>();
        var controller = new StudentsController(mediator);
        var cmd = new CreateStudentCommand("Ali", "Hassan", "12345", Substitute.For<IFormFile>());

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Success());
        (await controller.CreateStudent(cmd, CancellationToken.None)).Should().BeOfType<CreatedResult>();

        mediator.Send(cmd, Arg.Any<CancellationToken>()).Returns(Result.Failure(Error.Create("E", "M")));
        (await controller.CreateStudent(cmd, CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetStudents_ReturnsOk()
    {
        var mediator = Substitute.For<IMediator>();
        var page = PaginateList<PaginatedStudentsResponse>.CreateAsync([], 0, 1, 10);
        mediator.Send(Arg.Any<GetStudentsQuery>(), Arg.Any<CancellationToken>()).Returns(page);

        (await new StudentsController(mediator).GetStudents(new GetStudentsQuery(), CancellationToken.None))
            .Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(page);
    }
}
