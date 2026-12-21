namespace Application.Notifications.ExamSessionCompleted
{
    public sealed record ExamSessionCompletedDto(
        Guid SessionId,
        DateTime CompletedAtUtc,
        string Reason);
}
