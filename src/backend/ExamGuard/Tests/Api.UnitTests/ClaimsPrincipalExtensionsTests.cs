using System.Security.Claims;
using API;
using FluentAssertions;

namespace Api.UnitTests;

public class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetUserId_WithValidGuidClaim_ReturnsGuid()
    {
        var expected = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, expected.ToString())]));

        principal.GetUserId().Should().Be(expected);
    }

    [Fact]
    public void GetUserId_WithMissingClaim_ThrowsUnauthorizedAccessException()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        var act = () => principal.GetUserId();

        act.Should().Throw<UnauthorizedAccessException>();
    }

    [Fact]
    public void GetUserId_WithInvalidGuidClaim_ThrowsUnauthorizedAccessException()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "not-a-guid")]));

        var act = () => principal.GetUserId();

        act.Should().Throw<UnauthorizedAccessException>();
    }
}
