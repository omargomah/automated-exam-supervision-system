using FluentAssertions;
using Infrastructure.Services;

namespace Infrastructure.UnitTests.Services;

public class Sha256ApiKeyHasherTests
{
    private readonly Sha256ApiKeyHasher _hasher = new();

    [Fact]
    public void Hash_ReturnsDeterministicLowercase64HexString()
    {
        var h1 = _hasher.Hash("my-secret-key");
        var h2 = _hasher.Hash("my-secret-key");

        h1.Should().HaveLength(64);
        h1.Should().Be(h2);
        h1.Should().Be(h1.ToLowerInvariant());
    }

    [Fact]
    public void Verify_MatchesOriginalAndUppercaseStoredHash()
    {
        var hash = _hasher.Hash("secret-123");

        _hasher.Verify("secret-123", hash).Should().BeTrue();
        _hasher.Verify("secret-123", hash.ToUpperInvariant()).Should().BeTrue();
    }

    [Theory]
    [InlineData("", "abc")]
    [InlineData("secret", "")]
    [InlineData(null, "abc")]
    [InlineData("secret", null)]
    [InlineData("secret", "short")]
    public void Verify_WithInvalidInputs_ReturnsFalse(string? key, string? storedHash)
    {
        _hasher.Verify(key!, storedHash!).Should().BeFalse();
    }

    [Fact]
    public void Verify_WithWrongKey_ReturnsFalse()
    {
        var hash = _hasher.Hash("correct-key");

        _hasher.Verify("wrong-key", hash).Should().BeFalse();
    }
}
