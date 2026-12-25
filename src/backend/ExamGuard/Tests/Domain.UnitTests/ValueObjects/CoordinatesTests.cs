using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.ValueObjects;

public class CoordinatesTests
{
    [Fact]
    public void Create_WithNonNegativeValues_ReturnsSuccess()
    {
        var result = Coordinates.Create(0, 5);

        result.IsSuccess.Should().BeTrue();
        result.Value!.X.Should().Be(0);
        result.Value.Y.Should().Be(5);
        result.Value.ToString().Should().Be("(0, 5)");
    }

    [Fact]
    public void Create_WithNegativeX_ReturnsFailure()
    {
        Coordinates.Create(-1, 0).Error!.Code.Should().Be("Coordinates.InvalidX");
    }

    [Fact]
    public void Create_WithNegativeY_ReturnsFailure()
    {
        Coordinates.Create(0, -1).Error!.Code.Should().Be("Coordinates.InvalidY");
    }
}
