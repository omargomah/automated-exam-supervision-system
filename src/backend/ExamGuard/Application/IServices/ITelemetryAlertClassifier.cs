using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Domain.Enums;

namespace Application.IServices
{
    public sealed record TelemetryReading(
        double SoundLevel,
        double SoundThreshold,
        double SoundNoiseFloor,
        int AcousticSpikeCount,
        double RfLevel,
        int BleDeviceCount,
        int SuspiciousApCount,
        int WifiRssi);

    public sealed record TelemetryClassificationResult(
        TelemetryAlertType AlertType,
        decimal ConfidenceScore,
        IReadOnlyList<TelemetryAlertType> TriggeredSignals);

    public interface ITelemetryAlertClassifier
    {
        TelemetryClassificationResult? Classify(TelemetryReading reading, TelemetryIngestOptions options);
    }
}
