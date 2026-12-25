using Domain.Entities;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class AlertEventTests
{
    private static TelemetryAlert CreateAlert() =>
        TelemetryAlert.Create(Guid.NewGuid(), Guid.NewGuid(), TelemetryAlertType.AcousticAnomaly, 80m, 0.5m, 0.3m, true).Value!;

    [Fact]
    public void Review_WithValidInputs_TrimsNoteAndUpdatesProperties()
    {
        var alert = CreateAlert();
        var reviewerId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var result = alert.Review(reviewerId, AlertStatus.Confirmed, "  Verified incident  ");

        result.IsSuccess.Should().BeTrue();
        alert.Status.Should().Be(AlertStatus.Confirmed);
        alert.ReviewedById.Should().Be(reviewerId);
        alert.ReviewerNote.Should().Be("Verified incident");
        alert.ReviewedAt.Should().NotBeNull();
        alert.ReviewedAt!.Value.Should().BeOnOrAfter(before);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Review_WithBlankNote_SetsNoteToNull(string? note)
    {
        var alert = CreateAlert();

        var result = alert.Review(Guid.NewGuid(), AlertStatus.Rejected, note);

        result.IsSuccess.Should().BeTrue();
        alert.ReviewerNote.Should().BeNull();
    }

    [Fact]
    public void Review_WithEmptyReviewerId_ReturnsFailure()
    {
        var alert = CreateAlert();

        var result = alert.Review(Guid.Empty, AlertStatus.Confirmed);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AlertEvent.EmptyReviewerId");
        alert.Status.Should().Be(AlertStatus.Pending);
    }

    [Fact]
    public void Review_WithPendingStatus_ReturnsFailure()
    {
        var alert = CreateAlert();

        var result = alert.Review(Guid.NewGuid(), AlertStatus.Pending);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AlertEvent.InvalidReviewStatus");
        alert.Status.Should().Be(AlertStatus.Pending);
    }

    [Fact]
    public void Review_WithNoteTooLong_ReturnsFailure()
    {
        var alert = CreateAlert();

        var result = alert.Review(Guid.NewGuid(), AlertStatus.Confirmed, new string('n', Constants.AlertEvent.ReviewerNoteMaxLength + 1));

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AlertEvent.ReviewerNoteTooLong");
        alert.Status.Should().Be(AlertStatus.Pending);
    }

    [Fact]
    public void ConfidenceScoreVo_ReturnsValueObjectMatchingDecimalScore()
    {
        var alert = CreateAlert();

        alert.ConfidenceScoreVo.Value.Should().Be(80m);
    }
}
