using MediatR;

namespace Application.Notifications.AlertCreated
{
    public sealed record AlertCreatedNotification(
        Guid AlertId,
        Guid ExamSessionId) : INotification;
}
