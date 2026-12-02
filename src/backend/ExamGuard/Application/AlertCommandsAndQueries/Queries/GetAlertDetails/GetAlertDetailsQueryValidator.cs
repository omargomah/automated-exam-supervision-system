using Domain.Interfaces.IRepositories;
using FluentValidation;

namespace Application.AlertCommandsAndQueries.Queries.GetAlertDetails
{
    public sealed class GetAlertDetailsQueryValidator : AbstractValidator<GetAlertDetailsQuery>
    {
        public GetAlertDetailsQueryValidator(IAlertEventRepository alertEventRepository)
        {
            RuleFor(x => x.AlertId)
                .NotEmpty().WithMessage("Alert ID is required.")
                .MustAsync(alertEventRepository.ExistsAsync)
                .WithMessage("Alert does not exist.");
        }
    }
}
