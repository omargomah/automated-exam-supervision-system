using Application.ClassroomCommandsAndQueries.Commands.CreateClassroom;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.ClassroomCommandsAndQueries.Commands.CreateClassroom;

public class CreateClassroomCommandValidatorTests
{
    private readonly IClassroomRepository _repo = Substitute.For<IClassroomRepository>();

    [Fact]
    public async Task Validate_ValidUniqueClassroom_HasNoErrors()
    {
        _repo.IsNameUniqueAsync("Hall A", Arg.Any<CancellationToken>()).Returns(true);
        var result = await new CreateClassroomCommandValidator(_repo)
            .TestValidateAsync(new CreateClassroomCommand("Hall A", Constants.Classroom.MaxCapacity));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_InvalidOrDuplicateClassroom_ReportsErrors()
    {
        _repo.IsNameUniqueAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var validator = new CreateClassroomCommandValidator(_repo);

        var res = await validator.TestValidateAsync(new CreateClassroomCommand("", Constants.Classroom.MinCapacity - 1));
        res.ShouldHaveValidationErrorFor(x => x.name);
        res.ShouldHaveValidationErrorFor(x => x.capacity);

        var tooLong = await validator.TestValidateAsync(new CreateClassroomCommand(new string('A', Constants.Classroom.NameMaxLength + 1), Constants.Classroom.MaxCapacity + 1));
        tooLong.ShouldHaveValidationErrorFor(x => x.name);
        tooLong.ShouldHaveValidationErrorFor(x => x.capacity);
    }
}
