using Domain.Enums;
using Domain.Shared;
using MediatR;

namespace Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert
{
    public sealed record CreateTelemetryAlertCommand(
        Guid DeviceId,
        Guid ExamSessionId,
        TelemetryAlertType TelemetryAlertType,
        decimal ConfidenceScore,
        decimal RfLevel,
        decimal SoundLevel,
        bool IsSpike,
        int? BleDeviceCount = null,
        int? SuspiciousApCount = null) : IRequest<Result<Guid>>;
}
