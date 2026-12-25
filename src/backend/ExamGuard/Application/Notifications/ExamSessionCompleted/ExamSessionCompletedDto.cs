namespace Application.Notifications.ExamSessionCompleted
{
    public sealed record ExamSessionCompletedDto(
        Guid ExamSessionId,
        DateTime CompletedAtUtc,
        string Reason);
}
