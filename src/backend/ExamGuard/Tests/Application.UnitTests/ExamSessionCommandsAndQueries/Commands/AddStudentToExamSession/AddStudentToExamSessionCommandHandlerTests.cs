using Application.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession;

public class AddStudentToExamSessionCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenIdsInvalid_ReturnsFailureWithoutSaving()
    {
        var repo = Substitute.For<IExamSeatAssignmentRepository>();
        var uow = Substitute.For<IUnitOfWork>();

        var result = await new AddStudentToExamSessionCommandHandler(repo, uow, NullLogger<AddStudentToExamSessionCommandHandler>.Instance)
            .Handle(new AddStudentToExamSessionCommand(Guid.Empty, Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSeatAssignment.EmptyExamSessionId");
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_ReturnsFailure()
    {
        var repo = Substitute.For<IExamSeatAssignmentRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await new AddStudentToExamSessionCommandHandler(repo, uow, NullLogger<AddStudentToExamSessionCommandHandler>.Instance)
            .Handle(new AddStudentToExamSessionCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Database.SaveFailed");
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAndReturnsAssignmentId()
    {
        using var cts = new CancellationTokenSource();
        var repo = Substitute.For<IExamSeatAssignmentRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(cts.Token).Returns(1);

        var result = await new AddStudentToExamSessionCommandHandler(repo, uow, NullLogger<AddStudentToExamSessionCommandHandler>.Instance)
            .Handle(new AddStudentToExamSessionCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), cts.Token);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBe(Guid.Empty);
        await repo.Received(1).AddAsync(Arg.Is<ExamSeatAssignment>(a => a.Id == result.Value), cts.Token);
    }
}
