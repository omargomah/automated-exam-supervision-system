using Domain.Shared;
using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.GetAlertDetails
{
    public sealed record GetAlertDetailsQuery(Guid AlertId) : IRequest<Result<GetAlertDetailsResponse>>;
}
