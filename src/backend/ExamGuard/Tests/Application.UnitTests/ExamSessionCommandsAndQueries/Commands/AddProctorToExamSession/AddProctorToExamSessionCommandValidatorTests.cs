using Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession;
using Domain.Entities;
using Domain.Interfaces.IRepositories;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession;

public class AddProctorToExamSessionCommandValidatorTests
{
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();
    private readonly IApplicationUserRepository _userRepo = Substitute.For<IApplicationUserRepository>();

    private static ExamSession CreateSession(bool completed = false)
    {
        var s = ExamSession.Create("Math", DateTime.UtcNow, DateTime.UtcNow.AddHours(2), Guid.NewGuid(), Guid.NewGuid(), "s@examguard.local").Value!;
        if (completed) s.Complete();
        return s;
    }

    [Fact]
    public async Task Validate_ValidAssignment_HasNoErrors()
    {
        var session = CreateSession();
        var proctor = ApplicationUser.Create("Test", "Proctor", "p@examguard.local").Value!;
        _sessionRepo.GetWithDetailsAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _userRepo.GetUsersWithExamSessionByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([proctor]);
        _userRepo.GetIdsOfAllProctorsAsync(Arg.Any<CancellationToken>()).Returns(new[] { proctor.Id }.AsQueryable());

        var result = await new AddProctorToExamSessionCommandValidator(_sessionRepo, _userRepo)
            .TestValidateAsync(new AddProctorToExamSessionCommand(session.Id, proctor.Id));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_EmptyIdsOrMissingSession_ReportsErrors()
    {
        var validator = new AddProctorToExamSessionCommandValidator(_sessionRepo, _userRepo);
        var empty = await validator.TestValidateAsync(new AddProctorToExamSessionCommand(Guid.Empty, Guid.Empty));
        empty.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
        empty.ShouldHaveValidationErrorFor(x => x.ProctorId);

        _sessionRepo.GetWithDetailsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((ExamSession?)null);
        var missing = await validator.TestValidateAsync(new AddProctorToExamSessionCommand(Guid.NewGuid(), Guid.NewGuid()));
        missing.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
    }

    [Fact]
    public async Task Validate_CompletedSessionAndNonProctor_ReportsErrors()
    {
        var session = CreateSession(completed: true);
        var user = ApplicationUser.Create("Not", "Proctor", "n@examguard.local").Value!;
        _sessionRepo.GetWithDetailsAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _userRepo.GetUsersWithExamSessionByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([user]);
        _userRepo.GetIdsOfAllProctorsAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Guid>().AsQueryable());

        var result = await new AddProctorToExamSessionCommandValidator(_sessionRepo, _userRepo)
            .TestValidateAsync(new AddProctorToExamSessionCommand(session.Id, user.Id));

        result.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
        result.ShouldHaveValidationErrorFor(x => x.ProctorId);
    }
}
