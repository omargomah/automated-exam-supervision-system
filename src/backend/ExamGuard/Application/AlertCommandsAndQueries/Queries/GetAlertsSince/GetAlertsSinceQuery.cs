using Application.Notifications.AlertCreated;
using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.GetAlertsSince
{
    public sealed record GetAlertsSinceQuery(
        Guid ExamSessionId,
        DateTime Since) : IRequest<IReadOnlyList<AlertNotificationDto>>;
}
