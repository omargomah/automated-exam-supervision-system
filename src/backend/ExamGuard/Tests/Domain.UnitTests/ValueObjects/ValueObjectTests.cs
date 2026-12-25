using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.UnitTests.ValueObjects;

public class ValueObjectTests
{
    private sealed class TestValueObject(int a, string b) : ValueObject
    {
        public override IEnumerable<object> GetAtomicValues()
        {
            yield return a;
            yield return b;
        }
    }

    [Fact]
    public void Equals_SameAtomicValues_ReturnsTrueAndSameHashCode()
    {
        var first = new TestValueObject(1, "x");
        var second = new TestValueObject(1, "x");

        first.Equals(second).Should().BeTrue();
        first.Equals((object)second).Should().BeTrue();
        first.ValuesAreEqual(second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentAtomicValues_ReturnsFalse()
    {
        var first = new TestValueObject(1, "x");
        var second = new TestValueObject(2, "x");

        first.Equals(second).Should().BeFalse();
        first.ValuesAreEqual(second).Should().BeFalse();
    }

    [Fact]
    public void Equals_NullOrOtherType_ReturnsFalse()
    {
        var vo = new TestValueObject(1, "x");

        vo.Equals((ValueObject?)null).Should().BeFalse();
        vo.Equals((object?)null).Should().BeFalse();
        vo.Equals("not a value object").Should().BeFalse();
    }
}
