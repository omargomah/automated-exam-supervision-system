using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentValidation;

namespace Application.StudentCommandsAndQueries.Commands.CreateStudent
{
    public class CreateStudentCommandValidator : AbstractValidator<CreateStudentCommand>
    {
        public CreateStudentCommandValidator(IStudentRepository studentRepository)
        {
            RuleFor(x => x.FName)
                .NotEmpty().WithMessage("First name is required.")
                .MaximumLength(Constants.Student.FirstNameMaxLength)
                .WithMessage($"First name cannot exceed {Constants.Student.FirstNameMaxLength} characters.");

            RuleFor(x => x.LName)
                .NotEmpty().WithMessage("Last name is required.")
                .MaximumLength(Constants.Student.LastNameMaxLength)
                .WithMessage($"Last name cannot exceed {Constants.Student.LastNameMaxLength} characters.");

            RuleFor(x => x.StudentCode)
                .NotEmpty().WithMessage("Student code is required.")
                .MaximumLength(Constants.Student.StudentCodeMaxLength)
                .WithMessage($"Student code cannot exceed {Constants.Student.StudentCodeMaxLength} characters.")
                .Must(code => !string.IsNullOrWhiteSpace(code) && code.Trim().All(char.IsAsciiDigit))
                .WithMessage("Student code must contain integers only.")
                .MustAsync(studentRepository.IsStudentCodeUniqueAsync)
                .WithMessage("Student code already exists.");

            RuleFor(x => x.Image)
                .NotNull().WithMessage("Image is required.")
                .Must(file => file is not null && file.Length > 0)
                .WithMessage("Image cannot be empty.")
                .Must(file => file is null || file.Length < Constants.Student.MaxImageSizeInBytes)
                .WithMessage("Image size must be less than 3 MB.");
        }
    }
}
