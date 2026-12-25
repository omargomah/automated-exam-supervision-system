using Domain.Entities;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class RefreshTokenTests
{
    [Fact]
    public void Create_WithFutureExpiry_CreatesActiveToken()
    {
        var userId = Guid.NewGuid();
        var expiresOn = DateTime.UtcNow.AddDays(7);

        var token = RefreshToken.Create(userId, expiresOn);

        token.Id.Should().NotBe(Guid.Empty);
        token.UserId.Should().Be(userId);
        token.Token.Should().NotBeNullOrWhiteSpace();
        token.ExpiresOn.Should().Be(expiresOn);
        token.RevokedOn.Should().BeNull();
        token.IsExpired.Should().BeFalse();
        token.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_WithPastExpiry_IsExpiredAndNotActive()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(-1));

        token.IsExpired.Should().BeTrue();
        token.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Revoke_SetsRevokedOnAndMarksInactive()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), DateTime.UtcNow.AddDays(1));
        var before = DateTime.UtcNow;

        token.Revoke();

        token.RevokedOn.Should().NotBeNull();
        token.RevokedOn!.Value.Should().BeOnOrAfter(before);
        token.IsActive.Should().BeFalse();
    }
}
