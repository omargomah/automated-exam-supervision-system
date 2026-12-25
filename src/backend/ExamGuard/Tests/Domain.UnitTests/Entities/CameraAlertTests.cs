using Domain.Entities;
using Domain.Enums;
using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class CameraAlertTests
{
    private static MediaFile CreateMedia() => MediaFile.Create("https://cdn.example.com/v.mp4", "videos/1").Value!;

    [Fact]
    public void Create_WithValidMediaOverload_SetsPendingAlert()
    {
        var deviceId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var alertId = Guid.NewGuid();
        var media = CreateMedia();

        var result = CameraAlert.Create(deviceId, studentId, sessionId, VideoAlertType.LookingAway, 92.345m, media, alertId);

        result.IsSuccess.Should().BeTrue();
        var alert = result.Value!;
        alert.Id.Should().Be(alertId);
        alert.DeviceId.Should().Be(deviceId);
        alert.StudentId.Should().Be(studentId);
        alert.ExamSessionId.Should().Be(sessionId);
        alert.VideoAlertType.Should().Be(VideoAlertType.LookingAway);
        alert.ConfidenceScore.Should().Be(92.35m);
        alert.Status.Should().Be(AlertStatus.Pending);
        alert.Media.Should().Be(media);
    }

    [Fact]
    public void Create_WithUrlOverload_ValidatesMediaAndCreatesAlert()
    {
        var ok = CameraAlert.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), VideoAlertType.LookingAway, 50m, "https://cdn/v.mp4", "videos/1");
        ok.IsSuccess.Should().BeTrue();

        var fail = CameraAlert.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), VideoAlertType.LookingAway, 50m, "", "videos/1");
        fail.IsFail.Should().BeTrue();
        fail.Error!.Code.Should().Be("MediaFile.UrlEmpty");
    }

    [Fact]
    public void Create_WithInvalidInputs_ReturnsFailure()
    {
        CameraAlert.Create(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), VideoAlertType.LookingAway, 50m, CreateMedia())
            .Error!.Code.Should().Be("AlertEvent.EmptyDeviceId");
        CameraAlert.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, VideoAlertType.LookingAway, 50m, CreateMedia())
            .Error!.Code.Should().Be("AlertEvent.EmptyExamSessionId");
        CameraAlert.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), VideoAlertType.LookingAway, 100.1m, CreateMedia())
            .Error!.Code.Should().Be("ConfidenceScore.OutOfRange");
        CameraAlert.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), VideoAlertType.LookingAway, 50m, CreateMedia())
            .Error!.Code.Should().Be("CameraAlert.EmptyStudentId");
        CameraAlert.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), VideoAlertType.LookingAway, 50m, null!)
            .Error!.Code.Should().Be("CameraAlert.MediaNull");
    }

    [Fact]
    public void UpdateMedia_WithValidAndNull_BehavesCorrectly()
    {
        var alert = CameraAlert.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), VideoAlertType.LookingAway, 50m, CreateMedia()).Value!;
        var newMedia = MediaFile.Create("https://cdn.example.com/v2.mp4", "videos/2").Value!;

        alert.UpdateMedia(null!).Error!.Code.Should().Be("CameraAlert.MediaNull");
        alert.UpdateMedia(newMedia).IsSuccess.Should().BeTrue();
        alert.Media.Should().Be(newMedia);
    }
}
