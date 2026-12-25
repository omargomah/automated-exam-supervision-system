using Domain.Entities;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class SeatTests
{
    [Fact]
    public void Create_WithValidInputsAndOriginCoordinates_ReturnsSuccess()
    {
        var classroomId = Guid.NewGuid();
        var seatId = Guid.NewGuid();

        var result = Seat.Create(classroomId, 0, 0, 1, seatId);

        result.IsSuccess.Should().BeTrue();
        var seat = result.Value!;
        seat.Id.Should().Be(seatId);
        seat.ClassroomId.Should().Be(classroomId);
        seat.X_Coordinate.Should().Be(0);
        seat.Y_Coordinate.Should().Be(0);
        seat.Label.Should().Be(1);
        seat.Coordinates.X.Should().Be(0);
        seat.Coordinates.Y.Should().Be(0);
    }

    [Fact]
    public void Create_WithEmptyClassroomId_ReturnsFailure()
    {
        var result = Seat.Create(Guid.Empty, 1, 2, 1);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Seat.EmptyClassroomId");
    }

    [Theory]
    [InlineData(-1, 0, "Coordinates.InvalidX")]
    [InlineData(0, -1, "Coordinates.InvalidY")]
    public void Create_WithNegativeCoordinates_ReturnsFailure(int x, int y, string expectedCode)
    {
        var result = Seat.Create(Guid.NewGuid(), x, y, 1);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be(expectedCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_WithNonPositiveLabel_ReturnsFailure(int label)
    {
        var result = Seat.Create(Guid.NewGuid(), 1, 1, label);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Seat.InvalidLabel");
    }

    [Fact]
    public void UpdatePosition_WithValidCoordinates_UpdatesPosition()
    {
        var seat = Seat.Create(Guid.NewGuid(), 1, 2, 1).Value!;

        var result = seat.UpdatePosition(5, 8);

        result.IsSuccess.Should().BeTrue();
        seat.X_Coordinate.Should().Be(5);
        seat.Y_Coordinate.Should().Be(8);
    }

    [Fact]
    public void UpdatePosition_WithNegativeCoordinate_ReturnsFailureAndLeavesUnchanged()
    {
        var seat = Seat.Create(Guid.NewGuid(), 1, 2, 1).Value!;

        var result = seat.UpdatePosition(-1, 8);

        result.IsFail.Should().BeTrue();
        seat.X_Coordinate.Should().Be(1);
        seat.Y_Coordinate.Should().Be(2);
    }

    [Fact]
    public void UpdateLabel_WithPositiveLabel_UpdatesLabel()
    {
        var seat = Seat.Create(Guid.NewGuid(), 1, 2, 1).Value!;

        var result = seat.UpdateLabel(42);

        result.IsSuccess.Should().BeTrue();
        seat.Label.Should().Be(42);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void UpdateLabel_WithNonPositiveLabel_ReturnsFailureAndLeavesUnchanged(int label)
    {
        var seat = Seat.Create(Guid.NewGuid(), 1, 2, 1).Value!;

        var result = seat.UpdateLabel(label);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Seat.InvalidLabel");
        seat.Label.Should().Be(1);
    }
}
