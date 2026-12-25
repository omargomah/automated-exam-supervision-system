using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.GetPendingAlertCount
{
    public sealed record GetPendingAlertCountQuery(Guid ExamSessionId) : IRequest<int>;
}

