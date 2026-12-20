namespace API.Requests
{
    public sealed record IngestTelemetryRequest(
        string DeviceId,
        string HashKey,
        double SoundLevel,
        double SoundThreshold,
        double SoundNoiseFloor,
        int AcousticSpikeCount,
        double RfLevel,
        int BleDeviceCount,
        int SuspiciousApCount,
        int WifiRssi);
}
