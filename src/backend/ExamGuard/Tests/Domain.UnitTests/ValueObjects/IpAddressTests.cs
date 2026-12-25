using Domain.Shared;
using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.ValueObjects;

public class IpAddressTests
{
    [Theory]
    [InlineData("192.168.1.1", "192.168.1.1")]
    [InlineData("  ::1  ", "::1")]
    [InlineData("2001:db8::1", "2001:db8::1")]
    public void Create_WithValidIpv4OrIpv6_TrimsAndSucceeds(string input, string expected)
    {
        var result = IpAddress.Create(input);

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
        IpAddress.Create(input).Error!.Code.Should().Be("IpAddress.Empty");
    }

    [Fact]
    public void Create_WithTooLong_ReturnsTooLongError()
    {
        IpAddress.Create(new string('1', Constants.Device.IpAddressMaxLength + 1))
            .Error!.Code.Should().Be("IpAddress.TooLong");
    }

    [Theory]
    [InlineData("not-an-ip")]
    [InlineData("999.999.999.999")]
    public void Create_WithInvalidFormat_ReturnsInvalidFormatError(string input)
    {
        IpAddress.Create(input).Error!.Code.Should().Be("IpAddress.InvalidFormat");
    }
}
