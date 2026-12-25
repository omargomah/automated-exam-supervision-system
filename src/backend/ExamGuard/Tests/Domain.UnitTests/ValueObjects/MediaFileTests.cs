using Domain.Shared;
using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.ValueObjects;

public class MediaFileTests
{
    [Fact]
    public void Create_WithValidInputs_TrimsAndSucceeds()
    {
        var result = MediaFile.Create("  https://cdn.example.com/img.png  ", "  images/1  ");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Url.Should().Be("https://cdn.example.com/img.png");
        result.Value.PublicId.Should().Be("images/1");
        result.Value.ToString().Should().Be("https://cdn.example.com/img.png");
    }

    [Fact]
    public void Create_WithInvalidInputs_ReturnsExpectedErrors()
    {
        MediaFile.Create(" ", "id").Error!.Code.Should().Be("MediaFile.UrlEmpty");
        MediaFile.Create("https://x", " ").Error!.Code.Should().Be("MediaFile.PublicIdEmpty");
        MediaFile.Create(new string('u', Constants.MediaFile.UrlMaxLength + 1), "id").Error!.Code.Should().Be("MediaFile.UrlTooLong");
        MediaFile.Create("https://x", new string('p', Constants.MediaFile.PublicIdMaxLength + 1)).Error!.Code.Should().Be("MediaFile.PublicIdTooLong");
    }
}
