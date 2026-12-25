using Application.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;
using Domain.Entities;
using Domain.Interfaces.IRepositories;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;

public class AddSeatsToClassroomCommandValidatorTests
{
    private readonly IClassroomRepository _classroomRepo = Substitute.For<IClassroomRepository>();

    [Fact]
    public async Task Validate_ValidUniqueSeatsWithinCapacity_HasNoErrors()
    {
        var classroom = Classroom.Create("Hall A", 10).Value!;
        _classroomRepo.GetWithSeatsAsync(classroom.Id, Arg.Any<CancellationToken>()).Returns(classroom);

        var cmd = new AddSeatsToClassroomCommand(classroom.Id, [new SeatDto(0, 0, 1), new SeatDto(1, 0, 2)]);
        var result = await new AddSeatsToClassroomCommandValidator(_classroomRepo).TestValidateAsync(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_DuplicatesAndOverCapacity_ReportsErrors()
    {
        var classroom = Classroom.Create("Hall A", 1).Value!;
        _classroomRepo.GetWithSeatsAsync(classroom.Id, Arg.Any<CancellationToken>()).Returns(classroom);

        var cmd = new AddSeatsToClassroomCommand(classroom.Id, [new SeatDto(0, 0, 1), new SeatDto(0, 0, 1)]);
        var result = await new AddSeatsToClassroomCommandValidator(_classroomRepo).TestValidateAsync(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Seats);
    }
}
