using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.ValueObjects;

public class ConfidenceScoreTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(50.124, 50.12)]
    [InlineData(50.125, 50.13)]
    [InlineData(100, 100)]
    public void Create_WithinRange_RoundsAndSucceeds(decimal input, decimal expected)
    {
        var result = ConfidenceScore.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Value.Should().Be(expected);
        ((decimal)result.Value).Should().Be(expected);
        result.Value.ToString().Should().Be(expected.ToString("F2"));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void Create_OutOfRange_ReturnsFailure(decimal input)
    {
        var result = ConfidenceScore.Create(input);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ConfidenceScore.OutOfRange");
    }
}
