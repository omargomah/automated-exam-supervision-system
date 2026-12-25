using Domain.Entities;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class DeviceTests
{
    private static readonly string ValidHash = new('a', Constants.Device.ApiKeyHashMaxLength);

    private static Camera CreateCamera(DeviceStatus status = DeviceStatus.Offline, string? ip = "192.168.1.10") =>
        Camera.Create(Guid.NewGuid(), ValidHash, ip, status).Value!;

    [Fact]
    public void UpdateStatus_ToOnline_SetsStatusAndLastSeenAt()
    {
        var device = CreateCamera(DeviceStatus.Offline);
        var before = DateTime.UtcNow;

        var result = device.UpdateStatus(DeviceStatus.Online);

        result.IsSuccess.Should().BeTrue();
        device.Status.Should().Be(DeviceStatus.Online);
        device.LastSeenAt.Should().NotBeNull();
        device.LastSeenAt!.Value.Should().BeOnOrAfter(before);
    }

    [Fact]
    public void UpdateStatus_ToOffline_DoesNotSetLastSeenAt()
    {
        var device = CreateCamera(DeviceStatus.Offline);

        var result = device.UpdateStatus(DeviceStatus.Offline);

        result.IsSuccess.Should().BeTrue();
        device.Status.Should().Be(DeviceStatus.Offline);
        device.LastSeenAt.Should().BeNull();
    }

    [Theory]
    [InlineData("10.0.0.1", "10.0.0.1")]
    [InlineData("  ::1  ", "::1")]
    [InlineData(null, null)]
    [InlineData("   ", null)]
    public void UpdateIpAddress_WithValidOrBlank_UpdatesIp(string? input, string? expected)
    {
        var device = CreateCamera();

        var result = device.UpdateIpAddress(input);

        result.IsSuccess.Should().BeTrue();
        device.CurrentIpAddress.Should().Be(expected);
    }

    [Fact]
    public void UpdateIpAddress_WithInvalidIp_ReturnsFailureAndLeavesUnchanged()
    {
        var device = CreateCamera(ip: "192.168.1.10");

        var result = device.UpdateIpAddress("not-an-ip");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("IpAddress.InvalidFormat");
        device.CurrentIpAddress.Should().Be("192.168.1.10");
    }

    [Fact]
    public void RecordHeartbeat_WhenOffline_MarksOnlineSetsLastSeenAndValidIp()
    {
        var device = CreateCamera(DeviceStatus.Offline, "192.168.1.10");
        var before = DateTime.UtcNow;

        device.RecordHeartbeat("10.0.0.5");

        device.Status.Should().Be(DeviceStatus.Online);
        device.CurrentIpAddress.Should().Be("10.0.0.5");
        device.LastSeenAt.Should().NotBeNull();
        device.LastSeenAt!.Value.Should().BeOnOrAfter(before);
    }

    [Fact]
    public void RecordHeartbeat_WhenMaintenance_KeepsMaintenanceStatusAndIgnoresInvalidIp()
    {
        var device = CreateCamera(DeviceStatus.Maintenance, "192.168.1.10");

        device.RecordHeartbeat("invalid-ip");

        device.Status.Should().Be(DeviceStatus.Maintenance);
        device.CurrentIpAddress.Should().Be("192.168.1.10");
        device.LastSeenAt.Should().NotBeNull();
    }

    [Fact]
    public void UpdateApiKeyHash_WithValidHash_TrimsAndUpdates()
    {
        var device = CreateCamera();
        var newHash = new string('b', 32);

        var result = device.UpdateApiKeyHash($"  {newHash}  ");

        result.IsSuccess.Should().BeTrue();
        device.ApiKeyHash.Should().Be(newHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateApiKeyHash_WithBlankHash_ReturnsFailure(string hash)
    {
        var device = CreateCamera();

        var result = device.UpdateApiKeyHash(hash);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Device.EmptyApiKeyHash");
    }

    [Fact]
    public void UpdateApiKeyHash_WithHashTooLong_ReturnsFailure()
    {
        var device = CreateCamera();

        var result = device.UpdateApiKeyHash(new string('b', Constants.Device.ApiKeyHashMaxLength + 1));

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Device.ApiKeyHashTooLong");
    }

    [Fact]
    public void Relocate_WithValidClassroomId_UpdatesClassroomId()
    {
        var device = CreateCamera();
        var newClassroomId = Guid.NewGuid();

        var result = device.Relocate(newClassroomId);

        result.IsSuccess.Should().BeTrue();
        device.ClassroomId.Should().Be(newClassroomId);
    }

    [Fact]
    public void Relocate_WithEmptyClassroomId_ReturnsFailure()
    {
        var device = CreateCamera();
        var originalId = device.ClassroomId;

        var result = device.Relocate(Guid.Empty);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Device.EmptyClassroomId");
        device.ClassroomId.Should().Be(originalId);
    }
}
