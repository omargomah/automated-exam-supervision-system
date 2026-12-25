using Domain.Entities;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class EntityTests
{
    private sealed class TestEntity(Guid id) : Entity(id);
    private sealed class OtherTestEntity(Guid id) : Entity(id);

    [Fact]
    public void Equals_SameTypeAndSameNonEmptyId_ReturnsTrue()
    {
        var id = Guid.NewGuid();
        var first = new TestEntity(id);
        var second = new TestEntity(id);

        first.Equals(second).Should().BeTrue();
        first.Equals((object)second).Should().BeTrue();
        (first == second).Should().BeTrue();
        (first != second).Should().BeFalse();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void Equals_SameTypeAndDifferentIds_ReturnsFalse()
    {
        var first = new TestEntity(Guid.NewGuid());
        var second = new TestEntity(Guid.NewGuid());

        first.Equals(second).Should().BeFalse();
        first.Equals((object)second).Should().BeFalse();
        (first == second).Should().BeFalse();
        (first != second).Should().BeTrue();
    }

    [Fact]
    public void Equals_DifferentTypesWithSameId_ReturnsFalse()
    {
        var id = Guid.NewGuid();
        Entity first = new TestEntity(id);
        Entity second = new OtherTestEntity(id);

        first.Equals(second).Should().BeFalse();
        first.Equals((object)second).Should().BeFalse();
        (first == second).Should().BeFalse();
        (first != second).Should().BeTrue();
    }

    [Fact]
    public void Equals_NullOther_ReturnsFalse()
    {
        var entity = new TestEntity(Guid.NewGuid());

        entity.Equals((Entity?)null).Should().BeFalse();
        entity.Equals((object?)null).Should().BeFalse();
    }

    [Fact]
    public void Equals_NonEntityObject_ReturnsFalse()
    {
        var entity = new TestEntity(Guid.NewGuid());

        entity.Equals("not an entity").Should().BeFalse();
    }

    [Fact]
    public void Equals_BothHaveEmptyGuid_ReturnsFalse()
    {
        var first = new TestEntity(Guid.Empty);
        var second = new TestEntity(Guid.Empty);

        first.Equals(second).Should().BeFalse();
        (first == second).Should().BeFalse();
        (first != second).Should().BeTrue();
    }

    [Fact]
    public void Equals_OneHasEmptyGuid_ReturnsFalse()
    {
        var first = new TestEntity(Guid.Empty);
        var second = new TestEntity(Guid.NewGuid());

        first.Equals(second).Should().BeFalse();
        second.Equals(first).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperators_OneSideNull_ReturnsNotEqual()
    {
        Entity entity = new TestEntity(Guid.NewGuid());
        Entity? nullEntity = null;

        (entity == nullEntity).Should().BeFalse();
        (nullEntity == entity).Should().BeFalse();
        (entity != nullEntity).Should().BeTrue();
        (nullEntity != entity).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_BothNull_ReturnsTrue()
    {
        Entity? left = null;
        Entity? right = null;

        (left == right).Should().BeTrue();
    }

    [Fact]
    public void InequalityOperator_BothNull_ReturnsFalse()
    {
        Entity? left = null;
        Entity? right = null;

        (left != right).Should().BeFalse();
    }
}
