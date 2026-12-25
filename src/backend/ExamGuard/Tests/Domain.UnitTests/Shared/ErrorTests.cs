using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Shared;

public class ErrorTests
{
    [Fact]
    public void Create_SameCodeAndMessage_AreEqual()
    {
        var first = Error.Create("Code", "Message");
        var second = Error.Create("Code", "Message");

        first.Equals(second).Should().BeTrue();
        (first == second).Should().BeTrue();
        (first != second).Should().BeFalse();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentCode_ReturnsFalse()
    {
        var first = Error.Create("Code1", "Message");
        var second = Error.Create("Code2", "Message");

        first.Equals(second).Should().BeFalse();
        (first == second).Should().BeFalse();
        (first != second).Should().BeTrue();
    }

    [Fact]
    public void Equals_SameCodeDifferentMessage_ReturnsFalse()
    {
        var first = Error.Create("Code", "Message 1");
        var second = Error.Create("Code", "Message 2");

        first.Equals(second).Should().BeFalse();
        (first == second).Should().BeFalse();
        (first != second).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperators_BothNullAndOneNull_BehaveCorrectly()
    {
        Error? nullA = null;
        Error? nullB = null;
        var error = Error.Create("C", "M");

        (nullA == nullB).Should().BeTrue();
        (nullA != nullB).Should().BeFalse();
        (error == nullA).Should().BeFalse();
        (nullA == error).Should().BeFalse();
    }
}
