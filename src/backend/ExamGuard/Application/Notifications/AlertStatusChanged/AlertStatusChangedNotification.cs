using Domain.Enums;
using MediatR;

namespace Application.Notifications.AlertStatusChanged
{
    public sealed record AlertStatusChangedNotification(
        Guid AlertId,
        Guid ExamSessionId,
        AlertStatus PreviousStatus,
        AlertStatus NewStatus,
        Guid? ReviewedById,
        DateTime? ReviewedAt) : INotification;
}
