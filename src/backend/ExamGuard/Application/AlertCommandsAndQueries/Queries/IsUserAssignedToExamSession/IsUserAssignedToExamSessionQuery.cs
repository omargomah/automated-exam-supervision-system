using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.IsUserAssignedToExamSession
{
    public sealed record IsUserAssignedToExamSessionQuery(
        Guid UserId,
        Guid ExamSessionId,
        bool IsAdmin = false) : IRequest<bool>;
}
