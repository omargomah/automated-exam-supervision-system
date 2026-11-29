namespace Application.Notifications.AlertCreated
{
    public sealed record AlertNotificationDto(
        Guid AlertId,
        Guid ExamSessionId,
        string? StudentName,
        string RoomName,
        string ExamSessionTitle,
        string AlertType,
        decimal ConfidenceScore,
        DateTime CreatedAt);
}
