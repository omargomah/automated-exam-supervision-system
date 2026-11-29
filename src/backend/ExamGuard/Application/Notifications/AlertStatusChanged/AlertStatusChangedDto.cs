using Domain.Enums;

namespace Application.Notifications.AlertStatusChanged
{
    public sealed record AlertStatusChangedDto(
        Guid AlertId,
        Guid ExamSessionId,
        AlertStatus NewStatus,
        Guid? ReviewedById,
        DateTime? ReviewedAt);
}
