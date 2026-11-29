using Domain.Shared;
using MediatR;

namespace Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions
{
    public sealed record GetProctorActiveExamSessionsQuery(
        Guid ProctorId,
        int Page = 1,
        int PageSize = 10)
        : IRequest<PaginateList<GetProctorActiveExamSessionsResponse>>;
}
