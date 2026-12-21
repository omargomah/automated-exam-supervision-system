namespace Application.AlertCommandsAndQueries.Queries.GetAlertDetails
{
    public sealed record GetAlertDetailsResponse(
        string Type,
        object Data);

    public sealed record CameraAlertDetailsDto(
        Guid AlertId,
        Guid ExamSessionId,
        string StudentName,
        string StudentImageUrl,
        string EvidenceVideoUrl,
        string ClassroomName,
        decimal ConfidenceScore,
        string AlertType,
        DateTime CreatedAt);

    public sealed record TelemetryAlertDetailsDto(
        Guid AlertId,
        Guid ExamSessionId,
        string ClassroomName,
        decimal ConfidenceScore,
        string AlertType,
        DateTime CreatedAt,
        decimal RfLevel,
        decimal SoundLevel,
        int? BleDeviceCount,
        int? SuspiciousApCount);
}
