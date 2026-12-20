using Application.IServices;
using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Domain.Enums;
using Domain.Shared;

namespace Infrastructure.Services
{
    public sealed class TelemetryAlertClassifier : ITelemetryAlertClassifier
    {
        public TelemetryClassificationResult? Classify(TelemetryReading reading, TelemetryIngestOptions options)
        {
            var triggered = new List<(TelemetryAlertType Type, double Score)>(4);

            // 1. Acoustic anomaly
            if (reading.AcousticSpikeCount > 0 || reading.SoundLevel > reading.SoundThreshold)
            {
                double ratio = reading.SoundThreshold > 0
                    ? reading.SoundLevel / reading.SoundThreshold
                    : (reading.SoundLevel > 0 ? options.AcousticZeroThresholdRatio : 0.0);

                double ratioExcess = Math.Max(0.0, ratio - 1.0);
                double score = options.AcousticBaseConfidence
                    + (ratioExcess * options.AcousticRatioWeight)
                    + (reading.AcousticSpikeCount * options.AcousticPerSpikeBonus);

                triggered.Add((TelemetryAlertType.AcousticAnomaly, score));
            }

            // 2. BLE proximity
            if (reading.BleDeviceCount > options.BleDeviceCountThreshold)
            {
                int excess = reading.BleDeviceCount - options.BleDeviceCountThreshold;
                double score = options.BleBaseConfidence + (excess * options.BlePerDeviceBonus);
                triggered.Add((TelemetryAlertType.BleProximity, score));
            }

            // 3. Rogue hotspot
            if (reading.SuspiciousApCount > options.SuspiciousApCountThreshold)
            {
                int excess = reading.SuspiciousApCount - options.SuspiciousApCountThreshold;
                double score = options.HotspotBaseConfidence + (excess * options.HotspotPerApBonus);
                triggered.Add((TelemetryAlertType.RogueHotspot, score));
            }

            // 4. RF burst
            if (reading.RfLevel > options.RfBaselineVoltage)
            {
                double excess = reading.RfLevel - options.RfBaselineVoltage;
                double score = options.RfBaseConfidence + (excess * options.RfOverBaselineWeight);
                triggered.Add((TelemetryAlertType.RfSpike, score));
            }

            if (triggered.Count == 0)
            {
                return null;
            }

            TelemetryAlertType finalType;
            double rawConfidence;

            if (triggered.Count >= 2)
            {
                finalType = TelemetryAlertType.FusedRisk;
                rawConfidence = triggered.Max(t => t.Score) + options.FusedRiskBonus;
            }
            else
            {
                finalType = triggered[0].Type;
                rawConfidence = triggered[0].Score;
            }

            decimal confidence = Math.Clamp(
                Math.Round((decimal)rawConfidence, Constants.AlertEvent.ConfidenceScoreScale, MidpointRounding.AwayFromZero),
                Constants.AlertEvent.MinConfidenceScore,
                Constants.AlertEvent.MaxConfidenceScore);

            return new TelemetryClassificationResult(
                finalType,
                confidence,
                triggered.Select(t => t.Type).ToList());
        }
    }
}
