using Domain.Entities;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class TelemetryNodeTests
{
    private static readonly string ValidHash = new('a', Constants.Device.ApiKeyHashMaxLength);

    [Fact]
    public void Create_WithValidInputsAndOnline_SetsPropertiesAndNormalizesMac()
    {
        var classroomId = Guid.NewGuid();
        var nodeId = Guid.NewGuid();

        var result = TelemetryNode.Create(
            classroomId,
            "aa:bb:cc:dd:ee:ff",
            ValidHash,
            "192.168.1.20",
            DeviceStatus.Online,
            " 1.0 ",
            nodeId);

        result.IsSuccess.Should().BeTrue();
        var node = result.Value!;
        node.Id.Should().Be(nodeId);
        node.ClassroomId.Should().Be(classroomId);
        node.MacAddress.Should().Be("AA:BB:CC:DD:EE:FF");
        node.CurrentIpAddress.Should().Be("192.168.1.20");
        node.FirmwareVersion.Should().Be("1.0");
        node.LastSeenAt.Should().NotBeNull();
    }

    [Fact]
    public void Create_WithInvalidInputs_ReturnsFailure()
    {
        TelemetryNode.Create(Guid.Empty, "AA:BB:CC:DD:EE:FF", ValidHash)
            .Error!.Code.Should().Be("Device.EmptyClassroomId");
        TelemetryNode.Create(Guid.NewGuid(), "bad-mac", ValidHash)
            .Error!.Code.Should().Be("MacAddress.InvalidFormat");
        TelemetryNode.Create(Guid.NewGuid(), "AA:BB:CC:DD:EE:FF", ValidHash, firmwareVersion: new string('1', Constants.TelemetryNode.FirmwareVersionMaxLength + 1))
            .Error!.Code.Should().Be("TelemetryNode.FirmwareVersionTooLong");
    }

    [Fact]
    public void UpdateFirmwareVersion_WithValidBlankAndTooLong_BehavesCorrectly()
    {
        var node = TelemetryNode.Create(Guid.NewGuid(), "AA:BB:CC:DD:EE:FF", ValidHash, firmwareVersion: "1.0").Value!;

        node.UpdateFirmwareVersion(" 2.0 ").IsSuccess.Should().BeTrue();
        node.FirmwareVersion.Should().Be("2.0");

        node.UpdateFirmwareVersion("   ").IsSuccess.Should().BeTrue();
        node.FirmwareVersion.Should().BeNull();

        node.UpdateFirmwareVersion(new string('9', Constants.TelemetryNode.FirmwareVersionMaxLength + 1))
            .Error!.Code.Should().Be("TelemetryNode.FirmwareVersionTooLong");
    }
}
