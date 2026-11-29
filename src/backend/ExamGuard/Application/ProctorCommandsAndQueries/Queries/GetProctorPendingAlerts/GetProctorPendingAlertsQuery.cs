using Domain.Shared;
using MediatR;

namespace Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts
{
    public sealed record GetProctorPendingAlertsQuery(
        Guid ProctorId,
        int Page = 1,
        int PageSize = 10)
        : IRequest<PaginateList<GetProctorPendingAlertsResponse>>;
}
