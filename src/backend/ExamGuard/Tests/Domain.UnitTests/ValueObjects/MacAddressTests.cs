using Domain.Shared;
using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.ValueObjects;

public class MacAddressTests
{
    [Theory]
    [InlineData("aa:bb:cc:dd:ee:ff", "AA:BB:CC:DD:EE:FF")]
    [InlineData("  01-23-45-67-89-ab  ", "01-23-45-67-89-AB")]
    public void Create_WithValidFormat_TrimsAndUppercases(string input, string expected)
    {
        var result = MacAddress.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Value.Should().Be(expected);
        ((string)result.Value).Should().Be(expected);
        result.Value.ToString().Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlank_ReturnsEmptyError(string input)
    {
        MacAddress.Create(input).Error!.Code.Should().Be("MacAddress.Empty");
    }

    [Fact]
    public void Create_WithTooLong_ReturnsTooLongError()
    {
        MacAddress.Create(new string('A', Constants.TelemetryNode.MacAddressMaxLength + 1))
            .Error!.Code.Should().Be("MacAddress.TooLong");
    }

    [Theory]
    [InlineData("AA:BB:CC:DD:EE")]
    [InlineData("GG:BB:CC:DD:EE:FF")]
    [InlineData("AABBCCDDEEFF")]
    public void Create_WithInvalidFormat_ReturnsInvalidFormatError(string input)
    {
        MacAddress.Create(input).Error!.Code.Should().Be("MacAddress.InvalidFormat");
    }
}
