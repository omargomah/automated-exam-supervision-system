using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Shared;

public class ResultTests
{
    [Fact]
    public void Success_NonGeneric_SetsFlagsAndNullError()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFail.Should().BeFalse();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Failure_NonGeneric_SetsFlagsAndError()
    {
        var error = Error.Create("Code", "Message");
        var result = Result.Failure(error);

        result.IsSuccess.Should().BeFalse();
        result.IsFail.Should().BeTrue();
        result.Error.Should().Be(error);
    }

    [Fact]
    public void Success_Generic_ExposesValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_Generic_ReturnsDefaultValue()
    {
        var result = Result.Failure<string>(Error.Create("E", "M"));

        result.IsFail.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Fact]
    public void Create_WithNullAndNonNull_MapsCorrectly()
    {
        string? nullValue = null;
        Result<string> fromNull = nullValue;
        fromNull.IsFail.Should().BeTrue();
        fromNull.Error.Should().Be(Error.NullValue);

        Result<string> fromValue = "hello";
        fromValue.IsSuccess.Should().BeTrue();
        fromValue.Value.Should().Be("hello");
    }

    private sealed class ExposedResult(Error? error, bool isSuccess) : Result(error, isSuccess);

    [Fact]
    public void Constructor_InvalidCombinations_ThrowsInvalidOperationException()
    {
        var actSuccessWithError = () => new ExposedResult(Error.Create("E", "M"), true);
        var actFailureWithoutError = () => new ExposedResult(null, false);

        actSuccessWithError.Should().Throw<InvalidOperationException>();
        actFailureWithoutError.Should().Throw<InvalidOperationException>();
    }
}
