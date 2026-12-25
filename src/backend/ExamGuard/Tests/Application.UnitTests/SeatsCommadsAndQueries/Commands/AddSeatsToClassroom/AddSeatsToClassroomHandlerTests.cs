using Application.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;

public class AddSeatsToClassroomHandlerTests
{
    [Fact]
    public async Task Handle_WhenSeatInvalid_ReturnsFailureWithoutSaving()
    {
        var repo = Substitute.For<ISeatRepository>();
        var uow = Substitute.For<IUnitOfWork>();

        var result = await new AddSeatsToClassroomHandler(repo, uow, NullLogger<AddSeatsToClassroomHandler>.Instance)
            .Handle(new AddSeatsToClassroomCommand(Guid.NewGuid(), [new SeatDto(-1, 0, 1)]), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Coordinates.InvalidX");
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_ReturnsFailure()
    {
        var repo = Substitute.For<ISeatRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await new AddSeatsToClassroomHandler(repo, uow, NullLogger<AddSeatsToClassroomHandler>.Instance)
            .Handle(new AddSeatsToClassroomCommand(Guid.NewGuid(), [new SeatDto(0, 0, 1)]), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Database.SaveFailed");
    }

    [Fact]
    public async Task Handle_WhenSaveThrows_Rethrows()
    {
        var repo = Substitute.For<ISeatRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db fail"));

        var act = () => new AddSeatsToClassroomHandler(repo, uow, NullLogger<AddSeatsToClassroomHandler>.Instance)
            .Handle(new AddSeatsToClassroomCommand(Guid.NewGuid(), [new SeatDto(0, 0, 1)]), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Handle_WhenValid_AddsAllSeatsAndReturnsIds()
    {
        using var cts = new CancellationTokenSource();
        var repo = Substitute.For<ISeatRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(cts.Token).Returns(2);

        var result = await new AddSeatsToClassroomHandler(repo, uow, NullLogger<AddSeatsToClassroomHandler>.Instance)
            .Handle(new AddSeatsToClassroomCommand(Guid.NewGuid(), [new SeatDto(0, 0, 1), new SeatDto(1, 0, 2)]), cts.Token);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().HaveCount(2);
        await repo.Received(2).AddAsync(Arg.Any<Seat>(), cts.Token);
    }
}
