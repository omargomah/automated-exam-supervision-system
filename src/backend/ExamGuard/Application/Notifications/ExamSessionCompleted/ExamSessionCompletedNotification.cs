using MediatR;

namespace Application.Notifications.ExamSessionCompleted
{
    public sealed record ExamSessionCompletedNotification(
        Guid ExamSessionId,
        string Title,
        DateTime CompletedAtUtc,
        string Reason = "Expired") : INotification;
}
