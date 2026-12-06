using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentValidation;

namespace Application.ClassroomCommandsAndQueries.Commands.CreateClassroom
{
    public class CreateClassroomCommandValidator : AbstractValidator<CreateClassroomCommand>
    {
        public CreateClassroomCommandValidator(IClassroomRepository classroomRepository)
        {
            RuleFor(c => c.name)
                .NotEmpty().WithMessage("Classroom name cannot be empty.")
                .MaximumLength(Constants.Classroom.NameMaxLength).WithMessage($"Classroom name cannot exceed {Constants.Classroom.NameMaxLength} characters.")
                .MustAsync(classroomRepository.IsNameUniqueAsync).WithMessage("Classroom with the same name already exists.");

            RuleFor(c => c.capacity)
                .LessThanOrEqualTo(Constants.Classroom.MaxCapacity).WithMessage($"Classroom capacity cannot exceed {Constants.Classroom.MaxCapacity}.")
                .GreaterThanOrEqualTo(Constants.Classroom.MinCapacity).WithMessage($"Classroom capacity must be at least {Constants.Classroom.MinCapacity}.");
        }
    }
}
