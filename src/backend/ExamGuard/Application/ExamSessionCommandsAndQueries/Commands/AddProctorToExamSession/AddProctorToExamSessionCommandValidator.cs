using FluentValidation;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession
{
    public sealed class AddProctorToExamSessionCommandValidator : AbstractValidator<AddProctorToExamSessionCommand>
    {
        public AddProctorToExamSessionCommandValidator()
        {
            RuleFor(x => x.ExamSessionId)
                .NotEmpty()
                .WithMessage("Exam session ID is required.");

            RuleFor(x => x.ProctorIds)
                .NotEmpty()
                .WithMessage("At least one proctor ID must be provided.");

            RuleForEach(x => x.ProctorIds)
                .NotEmpty()
                .WithMessage("Proctor ID cannot be empty.");

            RuleFor(x => x.ProctorIds)
                .Must(ids => ids is null || ids.Distinct().Count() == ids.Count)
                .WithMessage("Duplicate proctor IDs found in the request.");
        }
    }
}
