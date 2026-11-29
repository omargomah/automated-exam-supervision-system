namespace Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts
{
    public sealed record GetProctorPendingAlertsResponse(
        Guid AlertId,
        Guid ExamSessionId,
        string? StudentName,
        string RoomName,
        string ExamSessionTitle,
        string AlertType,
        decimal ConfidenceScore,
        DateTime CreatedAt);
}
