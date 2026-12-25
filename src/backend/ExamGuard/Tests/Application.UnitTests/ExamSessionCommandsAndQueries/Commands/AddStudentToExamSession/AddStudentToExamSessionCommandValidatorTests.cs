using Application.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession;
using Domain.Entities;
using Domain.Interfaces.IRepositories;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession;

public class AddStudentToExamSessionCommandValidatorTests
{
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();
    private readonly IStudentRepository _studentRepo = Substitute.For<IStudentRepository>();
    private readonly ISeatRepository _seatRepo = Substitute.For<ISeatRepository>();

    [Fact]
    public async Task Validate_ValidAssignment_HasNoErrors()
    {
        var classroom = Classroom.Create("Hall A", 10).Value!;
        var session = ExamSession.Create("Math", DateTime.UtcNow, DateTime.UtcNow.AddHours(2), Guid.NewGuid(), classroom.Id, "s@examguard.local").Value!;
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(session, classroom);
        var studentId = Guid.NewGuid();
        var seat = Seat.Create(classroom.Id, 0, 0, 1).Value!;

        _sessionRepo.GetWithDetailsAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _studentRepo.ExistsAsync(studentId, Arg.Any<CancellationToken>()).Returns(true);
        _seatRepo.GetAsync(seat.Id, Arg.Any<CancellationToken>()).Returns(seat);

        var result = await new AddStudentToExamSessionCommandValidator(_sessionRepo, _studentRepo, _seatRepo)
            .TestValidateAsync(new AddStudentToExamSessionCommand(session.Id, studentId, seat.Id));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_EmptyIdsOrMissingEntities_ReportsErrors()
    {
        var validator = new AddStudentToExamSessionCommandValidator(_sessionRepo, _studentRepo, _seatRepo);
        var empty = await validator.TestValidateAsync(new AddStudentToExamSessionCommand(Guid.Empty, Guid.Empty, Guid.Empty));
        empty.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
        empty.ShouldHaveValidationErrorFor(x => x.StudentId);
        empty.ShouldHaveValidationErrorFor(x => x.SeatId);

        _sessionRepo.GetWithDetailsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((ExamSession?)null);
        var missing = await validator.TestValidateAsync(new AddStudentToExamSessionCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        missing.ShouldHaveValidationErrorFor(x => x.ExamSessionId);
    }
}
