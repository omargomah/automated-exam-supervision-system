using Domain.Shared;
using MediatR;

namespace Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry
{
    public sealed record IngestTelemetryCommand(
        string DeviceId,
        string HashKey,
        double SoundLevel,
        double SoundThreshold,
        double SoundNoiseFloor,
        int AcousticSpikeCount,
        double RfLevel,
        int BleDeviceCount,
        int SuspiciousApCount,
        int WifiRssi,
        string? RemoteIpAddress) : IRequest<Result<IngestTelemetryResponse>>;
}
