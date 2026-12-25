using Domain.Entities;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class CameraTests
{
    private static readonly string ValidHash = new('a', Constants.Device.ApiKeyHashMaxLength);

    [Fact]
    public void Create_WithValidInputsAndOnline_SetsPropertiesAndLastSeenAt()
    {
        var classroomId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var cameraId = Guid.NewGuid();

        var result = Camera.Create(
            classroomId,
            $"  {ValidHash}  ",
            "192.168.1.5",
            DeviceStatus.Online,
            "  cam-01  ",
            "  rtsp://cam/stream  ",
            4,
            5,
            seatId,
            id: cameraId);

        result.IsSuccess.Should().BeTrue();
        var camera = result.Value!;
        camera.Id.Should().Be(cameraId);
        camera.ClassroomId.Should().Be(classroomId);
        camera.ApiKeyHash.Should().Be(ValidHash);
        camera.HostName.Should().Be("cam-01");
        camera.StreamUrl.Should().Be("rtsp://cam/stream");
        camera.GridRows.Should().Be(4);
        camera.GridColumns.Should().Be(5);
        camera.GridStartSeatId.Should().Be(seatId);
        camera.LastSeenAt.Should().NotBeNull();
    }

    [Fact]
    public void Create_WithBlankOptionalStrings_SetsThemToNull()
    {
        var result = Camera.Create(Guid.NewGuid(), ValidHash, "   ", DeviceStatus.Offline, "   ", "   ");

        result.IsSuccess.Should().BeTrue();
        result.Value!.CurrentIpAddress.Should().BeNull();
        result.Value.HostName.Should().BeNull();
        result.Value.StreamUrl.Should().BeNull();
        result.Value.LastSeenAt.Should().BeNull();
    }

    [Fact]
    public void Create_WithInvalidBaseInputs_ReturnsFailure()
    {
        Camera.Create(Guid.Empty, ValidHash).Error!.Code.Should().Be("Device.EmptyClassroomId");
        Camera.Create(Guid.NewGuid(), " ").Error!.Code.Should().Be("Device.EmptyApiKeyHash");
        Camera.Create(Guid.NewGuid(), new string('x', Constants.Device.ApiKeyHashMaxLength + 1)).Error!.Code.Should().Be("Device.ApiKeyHashTooLong");
        Camera.Create(Guid.NewGuid(), ValidHash, "bad-ip").Error!.Code.Should().Be("IpAddress.InvalidFormat");
    }

    [Fact]
    public void Create_WithInvalidCameraSpecificInputs_ReturnsFailure()
    {
        Camera.Create(Guid.NewGuid(), ValidHash, hostName: new string('h', Constants.Camera.HostNameMaxLength + 1))
            .Error!.Code.Should().Be("Camera.HostNameTooLong");
        Camera.Create(Guid.NewGuid(), ValidHash, streamUrl: new string('s', Constants.Camera.StreamUrlMaxLength + 1))
            .Error!.Code.Should().Be("Camera.StreamUrlTooLong");
        Camera.Create(Guid.NewGuid(), ValidHash, gridRows: 0)
            .Error!.Code.Should().Be("Camera.InvalidGridRows");
        Camera.Create(Guid.NewGuid(), ValidHash, gridColumns: -1)
            .Error!.Code.Should().Be("Camera.InvalidGridColumns");
        Camera.Create(Guid.NewGuid(), ValidHash, gridStartSeatId: Guid.Empty)
            .Error!.Code.Should().Be("Camera.EmptyGridStartSeatId");
    }

    [Fact]
    public void UpdateStreamInfo_WithValidAndBlankValues_UpdatesCorrectly()
    {
        var camera = Camera.Create(Guid.NewGuid(), ValidHash, hostName: "old", streamUrl: "rtsp://old").Value!;

        camera.UpdateStreamInfo("  new-host  ", "  rtsp://new  ").IsSuccess.Should().BeTrue();
        camera.HostName.Should().Be("new-host");
        camera.StreamUrl.Should().Be("rtsp://new");

        camera.UpdateStreamInfo("   ", null).IsSuccess.Should().BeTrue();
        camera.HostName.Should().BeNull();
        camera.StreamUrl.Should().BeNull();
    }

    [Fact]
    public void UpdateStreamInfo_WithTooLongValues_ReturnsFailure()
    {
        var camera = Camera.Create(Guid.NewGuid(), ValidHash).Value!;

        camera.UpdateStreamInfo(new string('h', Constants.Camera.HostNameMaxLength + 1), null)
            .Error!.Code.Should().Be("Camera.HostNameTooLong");
        camera.UpdateStreamInfo(null, new string('s', Constants.Camera.StreamUrlMaxLength + 1))
            .Error!.Code.Should().Be("Camera.StreamUrlTooLong");
    }

    [Fact]
    public void Calibrate_WithValidInputs_UpdatesGridAndCalibratedAt()
    {
        var camera = Camera.Create(Guid.NewGuid(), ValidHash).Value!;
        var seatId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var result = camera.Calibrate(3, 4, seatId);

        result.IsSuccess.Should().BeTrue();
        camera.GridRows.Should().Be(3);
        camera.GridColumns.Should().Be(4);
        camera.GridStartSeatId.Should().Be(seatId);
        camera.CalibratedAt.Should().NotBeNull();
        camera.CalibratedAt!.Value.Should().BeOnOrAfter(before);
    }

    [Fact]
    public void Calibrate_WithInvalidInputs_ReturnsFailure()
    {
        var camera = Camera.Create(Guid.NewGuid(), ValidHash).Value!;

        camera.Calibrate(0, 4, Guid.NewGuid()).Error!.Code.Should().Be("Camera.InvalidGridRows");
        camera.Calibrate(3, 0, Guid.NewGuid()).Error!.Code.Should().Be("Camera.InvalidGridColumns");
        camera.Calibrate(3, 4, Guid.Empty).Error!.Code.Should().Be("Camera.EmptyGridStartSeatId");
    }
}
