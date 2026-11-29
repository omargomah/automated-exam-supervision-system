using Domain.Enums;
using MediatR;

namespace Application.Notifications.AlertStatusChanged
{
    public sealed record AlertStatusChangedNotification(
        Guid AlertId,
        Guid ExamSessionId,
        AlertStatus NewStatus,
        Guid? ReviewedById,
        DateTime? ReviewedAt) : INotification;
}
