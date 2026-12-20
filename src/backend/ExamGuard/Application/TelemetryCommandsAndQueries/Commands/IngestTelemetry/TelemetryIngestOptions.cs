namespace Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry
{
    public sealed class TelemetryIngestOptions
    {
        public const string SectionName = "TelemetryIngest";

        // Cooldown window in seconds to suppress duplicate alerts of the same type per node.
        public int CooldownSeconds { get; set; } = 60;

        // Detection thresholds
        public int BleDeviceCountThreshold { get; set; } = 0;
        public int SuspiciousApCountThreshold { get; set; } = 0;

        // Placeholder default: RF sensing is disabled during early testing.
        public double RfBaselineVoltage { get; set; } = 3.2;

        // Acoustic confidence parameters (placeholder defaults - tune with real classroom data)
        public double AcousticBaseConfidence { get; set; } = 50.0;
        public double AcousticRatioWeight { get; set; } = 25.0;
        public double AcousticPerSpikeBonus { get; set; } = 5.0;
        public double AcousticZeroThresholdRatio { get; set; } = 2.0;

        // BLE proximity confidence parameters
        public double BleBaseConfidence { get; set; } = 60.0;
        public double BlePerDeviceBonus { get; set; } = 10.0;

        // Rogue hotspot confidence parameters
        public double HotspotBaseConfidence { get; set; } = 70.0;
        public double HotspotPerApBonus { get; set; } = 10.0;

        // RF burst confidence parameters
        public double RfBaseConfidence { get; set; } = 60.0;
        public double RfOverBaselineWeight { get; set; } = 30.0;

        // Bonus added to the highest triggered signal confidence when 2+ signals fire together
        public double FusedRiskBonus { get; set; } = 15.0;
    }
}
