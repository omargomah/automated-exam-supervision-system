using Application.ExamSessionCommandsAndQueries.Commands.CreateExamSession;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Commands.CreateExamSession;

public class CreateExamSessionCommandValidatorTests
{
    private readonly IClassroomRepository _classroomRepo = Substitute.For<IClassroomRepository>();
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();

    [Fact]
    public async Task Validate_ValidCommand_HasNoErrors()
    {
        var classroomId = Guid.NewGuid();
        var start = DateTime.UtcNow.AddHours(1);
        var end = start.AddHours(2);
        _classroomRepo.IsClassRoomExist(classroomId, Arg.Any<CancellationToken>()).Returns(true);
        _sessionRepo.IsClassRoomAvailableForSession(start, end, classroomId).Returns(true);

        var result = await new CreateExamSessionCommandValidator(_classroomRepo, _sessionRepo)
            .TestValidateAsync(new CreateExamSessionCommand("Math", start, end, classroomId, Guid.NewGuid(), "staff@examguard.local"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_InvalidFieldsAndUnavailableClassroom_ReportsErrors()
    {
        _classroomRepo.IsClassRoomExist(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);
        _sessionRepo.IsClassRoomAvailableForSession(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<Guid>()).Returns(false);
        var start = DateTime.UtcNow.AddHours(-1);
        var end = start.AddHours(-1);

        var result = await new CreateExamSessionCommandValidator(_classroomRepo, _sessionRepo)
            .TestValidateAsync(new CreateExamSessionCommand(new string('T', Constants.ExamSession.TitleMaxLength + 1), start, end, Guid.NewGuid(), Guid.Empty, "bad-email"));

        result.ShouldHaveValidationErrorFor(x => x.Title);
        result.ShouldHaveValidationErrorFor(x => x.StartTime);
        result.ShouldHaveValidationErrorFor(x => x.EndTime);
        result.ShouldHaveValidationErrorFor(x => x.SupervisorId);
        result.ShouldHaveValidationErrorFor(x => x.ClassRoomId);
        result.ShouldHaveValidationErrorFor(x => x.ClassroomStaffEmail);
    }
}
