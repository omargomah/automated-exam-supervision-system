using Domain.Shared;
using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.ValueObjects;

public class EmailTests
{
    [Fact]
    public void Create_WithValidEmail_TrimsAndSucceeds()
    {
        var result = Email.Create("  user@example.com  ");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Value.Should().Be("user@example.com");
        result.Value.ToString().Should().Be("user@example.com");
        ((string)result.Value).Should().Be("user@example.com");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankEmail_ReturnsEmptyError(string email)
    {
        Email.Create(email).Error!.Code.Should().Be("Email.Empty");
    }

    [Fact]
    public void Create_WithTooLongEmail_ReturnsTooLongError()
    {
        var email = new string('a', Constants.ApplicationUser.EmailMaxLength) + "@example.com";

        Email.Create(email).Error!.Code.Should().Be("Email.TooLong");
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("a@b")]
    [InlineData("@b.com")]
    [InlineData("a@b.")]
    [InlineData("a b@c.com")]
    public void Create_WithInvalidFormat_ReturnsInvalidFormatError(string email)
    {
        Email.Create(email).Error!.Code.Should().Be("Email.InvalidFormat");
    }
}
