using Application.ExamSessionCommandsAndQueries.Commands.CreateExamSession;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Commands.CreateExamSession;

public class CreateExamSessionCommandHandlerTests
{
    private static CreateExamSessionCommand ValidCommand(string email = "staff@examguard.local") =>
        new("Math Midterm", DateTime.UtcNow, DateTime.UtcNow.AddHours(2), Guid.NewGuid(), Guid.NewGuid(), email);

    [Fact]
    public async Task Handle_WhenEmailInvalid_ReturnsFailureWithoutSaving()
    {
        var repo = Substitute.For<IExamSessionRepository>();
        var uow = Substitute.For<IUnitOfWork>();

        var result = await new CreateExamSessionCommandHandler(repo, NullLogger<CreateExamSessionCommandHandler>.Instance, uow)
            .Handle(ValidCommand("bad-email"), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Email.InvalidFormat");
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_ReturnsFailure()
    {
        var repo = Substitute.For<IExamSessionRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await new CreateExamSessionCommandHandler(repo, NullLogger<CreateExamSessionCommandHandler>.Instance, uow)
            .Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("CreateExamSessionCommandHandler");
    }

    [Fact]
    public async Task Handle_WhenValid_AddsSessionAndReturnsSuccess()
    {
        using var cts = new CancellationTokenSource();
        var repo = Substitute.For<IExamSessionRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(cts.Token).Returns(1);

        var result = await new CreateExamSessionCommandHandler(repo, NullLogger<CreateExamSessionCommandHandler>.Instance, uow)
            .Handle(ValidCommand(), cts.Token);

        result.IsSuccess.Should().BeTrue();
        await repo.Received(1).AddAsync(Arg.Is<ExamSession>(s => s.Title == "Math Midterm"), Arg.Any<CancellationToken>());
    }
}
