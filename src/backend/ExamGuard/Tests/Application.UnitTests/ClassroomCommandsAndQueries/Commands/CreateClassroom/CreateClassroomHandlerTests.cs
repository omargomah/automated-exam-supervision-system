using Application.ClassroomCommandsAndQueries.Commands.CreateClassroom;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.ClassroomCommandsAndQueries.Commands.CreateClassroom;

public class CreateClassroomHandlerTests
{
    [Fact]
    public async Task Handle_WhenSaveReturnsZero_ReturnsFailure()
    {
        var repo = Substitute.For<IClassroomRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await new CreateClassroomHandler(repo, uow, NullLogger<CreateClassroomHandler>.Instance)
            .Handle(new CreateClassroomCommand("Hall A", 15), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.CreateFailed");
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAndReturnsIdWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var repo = Substitute.For<IClassroomRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(cts.Token).Returns(1);

        var result = await new CreateClassroomHandler(repo, uow, NullLogger<CreateClassroomHandler>.Instance)
            .Handle(new CreateClassroomCommand("Hall A", 15), cts.Token);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBe(Guid.Empty);
        await repo.Received(1).AddAsync(Arg.Is<Classroom>(c => c.Id == result.Value && c.Name == "Hall A"), cts.Token);
    }
}
