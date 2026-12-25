namespace Application.Notifications.PendingAlertsChanged
{
    public sealed record PendingAlertsChangedDto(
        Guid ExamSessionId,
        int PendingCount);
}

