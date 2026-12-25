using MediatR;

namespace Application.Notifications.ExamSessionStarted
{
    public sealed record ExamSessionStartedNotification(Guid ExamSessionId) : INotification;
}
