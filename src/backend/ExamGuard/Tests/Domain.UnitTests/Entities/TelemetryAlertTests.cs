using Domain.Entities;
using Domain.Enums;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class TelemetryAlertTests
{
    [Fact]
    public void Create_WithValidInputs_RoundsLevelsAndSetsPending()
    {
        var deviceId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var alertId = Guid.NewGuid();

        var result = TelemetryAlert.Create(
            deviceId,
            sessionId,
            TelemetryAlertType.FusedRisk,
            75.555m,
            1.23455m,
            0.98765m,
            true,
            bleDeviceCount: 3,
            suspiciousApCount: 1,
            id: alertId);

        result.IsSuccess.Should().BeTrue();
        var alert = result.Value!;
        alert.Id.Should().Be(alertId);
        alert.DeviceId.Should().Be(deviceId);
        alert.ExamSessionId.Should().Be(sessionId);
        alert.TelemetryAlertType.Should().Be(TelemetryAlertType.FusedRisk);
        alert.ConfidenceScore.Should().Be(75.56m);
        alert.RfLevel.Should().Be(1.2346m);
        alert.SoundLevel.Should().Be(0.9877m);
        alert.BleDeviceCount.Should().Be(3);
        alert.SuspiciousApCount.Should().Be(1);
        alert.Status.Should().Be(AlertStatus.Pending);
    }

    [Fact]
    public void Create_WithInvalidInputs_ReturnsFailure()
    {
        TelemetryAlert.Create(Guid.Empty, Guid.NewGuid(), TelemetryAlertType.RfSpike, 50m, 1m, 1m, false)
            .Error!.Code.Should().Be("AlertEvent.EmptyDeviceId");
        TelemetryAlert.Create(Guid.NewGuid(), Guid.Empty, TelemetryAlertType.RfSpike, 50m, 1m, 1m, false)
            .Error!.Code.Should().Be("AlertEvent.EmptyExamSessionId");
        TelemetryAlert.Create(Guid.NewGuid(), Guid.NewGuid(), TelemetryAlertType.RfSpike, -0.01m, 1m, 1m, false)
            .Error!.Code.Should().Be("ConfidenceScore.OutOfRange");
        TelemetryAlert.Create(Guid.NewGuid(), Guid.NewGuid(), TelemetryAlertType.BleProximity, 50m, 1m, 1m, false, bleDeviceCount: -1)
            .Error!.Code.Should().Be("TelemetryAlert.InvalidBleDeviceCount");
        TelemetryAlert.Create(Guid.NewGuid(), Guid.NewGuid(), TelemetryAlertType.RogueHotspot, 50m, 1m, 1m, false, suspiciousApCount: -1)
            .Error!.Code.Should().Be("TelemetryAlert.InvalidSuspiciousApCount");
    }

    [Fact]
    public void Create_WithZeroAndNullCounts_ReturnsSuccess()
    {
        var result = TelemetryAlert.Create(Guid.NewGuid(), Guid.NewGuid(), TelemetryAlertType.AcousticAnomaly, 0m, 0m, 0m, false, 0, null);

        result.IsSuccess.Should().BeTrue();
        result.Value!.BleDeviceCount.Should().Be(0);
        result.Value.SuspiciousApCount.Should().BeNull();
    }
}
