using FluentValidation;

namespace Application.AlertCommandsAndQueries.Queries.GetAlertsSince
{
    public sealed class GetAlertsSinceQueryValidator : AbstractValidator<GetAlertsSinceQuery>
    {
        public GetAlertsSinceQueryValidator()
        {
            RuleFor(x => x.ExamSessionId)
                .NotEmpty().WithMessage("Exam session ID is required.");

            RuleFor(x => x.Since)
                .NotEmpty().WithMessage("Since timestamp is required.")
                .Must(since =>
                {
                    DateTime sinceUtc = since.Kind switch
                    {
                        DateTimeKind.Utc => since,
                        DateTimeKind.Local => since.ToUniversalTime(),
                        _ => DateTime.SpecifyKind(since, DateTimeKind.Utc)
                    };
                    return sinceUtc <= DateTime.UtcNow;
                })
                .WithMessage("Since timestamp cannot be in the future.");
        }
    }
}
