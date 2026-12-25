using Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession;

public class AddProctorToExamSessionCommandHandlerTests
{
    private static (ExamSession Session, ApplicationUser Proctor) CreatePair()
    {
        var session = ExamSession.Create("Math", DateTime.UtcNow, DateTime.UtcNow.AddHours(2), Guid.NewGuid(), Guid.NewGuid(), "s@examguard.local").Value!;
        var proctor = ApplicationUser.Create("Test", "Proctor", "p@examguard.local").Value!;
        return (session, proctor);
    }

    [Fact]
    public async Task Handle_WhenAddProctorFails_ReturnsFailureWithoutSaving()
    {
        var (session, proctor) = CreatePair();
        session.Complete();
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var userRepo = Substitute.For<IApplicationUserRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        sessionRepo.GetWithDetailsAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        userRepo.GetUsersWithExamSessionByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([proctor]);

        var result = await new AddProctorToExamSessionCommandHandler(sessionRepo, userRepo, uow, NullLogger<AddProctorToExamSessionCommandHandler>.Instance)
            .Handle(new AddProctorToExamSessionCommand(session.Id, proctor.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.AlreadyCompleted");
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_ReturnsFailure()
    {
        var (session, proctor) = CreatePair();
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var userRepo = Substitute.For<IApplicationUserRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        sessionRepo.GetWithDetailsAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        userRepo.GetUsersWithExamSessionByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([proctor]);
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await new AddProctorToExamSessionCommandHandler(sessionRepo, userRepo, uow, NullLogger<AddProctorToExamSessionCommandHandler>.Instance)
            .Handle(new AddProctorToExamSessionCommand(session.Id, proctor.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Database.SaveFailed");
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAndReturnsSuccess()
    {
        using var cts = new CancellationTokenSource();
        var (session, proctor) = CreatePair();
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var userRepo = Substitute.For<IApplicationUserRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        sessionRepo.GetWithDetailsAsync(session.Id, cts.Token).Returns(session);
        userRepo.GetUsersWithExamSessionByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), cts.Token).Returns([proctor]);
        uow.SaveChangesAsync(cts.Token).Returns(1);

        var result = await new AddProctorToExamSessionCommandHandler(sessionRepo, userRepo, uow, NullLogger<AddProctorToExamSessionCommandHandler>.Instance)
            .Handle(new AddProctorToExamSessionCommand(session.Id, proctor.Id), cts.Token);

        result.IsSuccess.Should().BeTrue();
        session.Proctors.Should().ContainSingle(p => p.Id == proctor.Id);
    }
}
