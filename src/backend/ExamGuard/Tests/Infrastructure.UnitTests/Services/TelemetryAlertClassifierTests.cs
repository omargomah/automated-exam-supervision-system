using Application.IServices;
using Application.Options;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Services;

namespace Infrastructure.UnitTests.Services;

public class TelemetryAlertClassifierTests
{
    private readonly TelemetryAlertClassifier _classifier = new();
    private readonly TelemetryIngestOptions _options = new()
    {
        BleDeviceCountThreshold = 2,
        SuspiciousApCountThreshold = 1,
        RfBaselineVoltage = 1.0,
        AcousticBaseConfidence = 60,
        AcousticRatioWeight = 10,
        AcousticPerSpikeBonus = 5,
        AcousticZeroThresholdRatio = 2.0,
        BleBaseConfidence = 50,
        BlePerDeviceBonus = 10,
        HotspotBaseConfidence = 55,
        HotspotPerApBonus = 15,
        RfBaseConfidence = 65,
        RfOverBaselineWeight = 20,
        FusedRiskBonus = 15
    };

    private static TelemetryReading Baseline() => new(0.1, 0.5, 0.05, 0, 1.0, 2, 1, -60);

    [Fact]
    public void Classify_WhenAllReadingsAtOrBelowThresholds_ReturnsNull()
    {
        _classifier.Classify(Baseline(), _options).Should().BeNull();
    }

    [Fact]
    public void Classify_WhenOnlyAcousticTriggeredWithZeroThreshold_ReturnsAcousticAnomaly()
    {
        var reading = Baseline() with { SoundLevel = 0.5, SoundThreshold = 0.0, AcousticSpikeCount = 1 };

        var result = _classifier.Classify(reading, _options);

        result.Should().NotBeNull();
        result!.AlertType.Should().Be(TelemetryAlertType.AcousticAnomaly);
        result.ConfidenceScore.Should().Be(75m); // 60 + (2.0-1.0)*10 + 1*5
        result.TriggeredSignals.Should().Equal(TelemetryAlertType.AcousticAnomaly);
    }

    [Fact]
    public void Classify_WhenOnlyBleTriggered_ReturnsBleProximity()
    {
        var reading = Baseline() with { BleDeviceCount = 4 };

        var result = _classifier.Classify(reading, _options);

        result.Should().NotBeNull();
        result!.AlertType.Should().Be(TelemetryAlertType.BleProximity);
        result.ConfidenceScore.Should().Be(70m); // 50 + (4-2)*10
    }

    [Fact]
    public void Classify_WhenOnlyHotspotTriggered_ReturnsRogueHotspot()
    {
        var reading = Baseline() with { SuspiciousApCount = 2 };

        var result = _classifier.Classify(reading, _options);

        result.Should().NotBeNull();
        result!.AlertType.Should().Be(TelemetryAlertType.RogueHotspot);
        result.ConfidenceScore.Should().Be(70m); // 55 + (2-1)*15
    }

    [Fact]
    public void Classify_WhenOnlyRfTriggered_ReturnsRfSpike()
    {
        var reading = Baseline() with { RfLevel = 1.5 };

        var result = _classifier.Classify(reading, _options);

        result.Should().NotBeNull();
        result!.AlertType.Should().Be(TelemetryAlertType.RfSpike);
        result.ConfidenceScore.Should().Be(75m); // 65 + (1.5-1.0)*20
    }

    [Fact]
    public void Classify_WhenMultipleSignalsTriggered_ReturnsFusedRiskAndClampsTo100()
    {
        var reading = Baseline() with { RfLevel = 3.0, BleDeviceCount = 5 };

        var result = _classifier.Classify(reading, _options);

        result.Should().NotBeNull();
        result!.AlertType.Should().Be(TelemetryAlertType.FusedRisk);
        result.ConfidenceScore.Should().Be(100m);
        result.TriggeredSignals.Should().BeEquivalentTo([TelemetryAlertType.BleProximity, TelemetryAlertType.RfSpike]);
    }
}
