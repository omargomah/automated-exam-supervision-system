using Domain.Entities;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class ClassroomTests
{
    [Fact]
    public void Create_WithValidInputs_TrimsNameAndSetsProperties()
    {
        var id = Guid.NewGuid();

        var result = Classroom.Create("  Hall A  ", Constants.Classroom.MaxCapacity, id);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(id);
        result.Value.Name.Should().Be("Hall A");
        result.Value.Capacity.Should().Be(Constants.Classroom.MaxCapacity);
        result.Value.Seats.Should().BeEmpty();
        result.Value.Devices.Should().BeEmpty();
        result.Value.ExamSessions.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_ReturnsFailure(string name)
    {
        var result = Classroom.Create(name, 10);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.NameEmpty");
    }

    [Fact]
    public void Create_WithNameTooLong_ReturnsFailure()
    {
        var result = Classroom.Create(new string('A', Constants.Classroom.NameMaxLength + 1), 10);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.NameTooLong");
    }

    [Fact]
    public void Create_WithCapacityBelowMin_ReturnsFailure()
    {
        var result = Classroom.Create("Hall A", Constants.Classroom.MinCapacity - 1);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.InvalidCapacity");
    }

    [Fact]
    public void Create_WithCapacityAboveMax_ReturnsFailure()
    {
        var result = Classroom.Create("Hall A", Constants.Classroom.MaxCapacity + 1);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.InvalidCapacity");
    }

    [Fact]
    public void Update_WithValidInputs_TrimsAndUpdates()
    {
        var classroom = Classroom.Create("Hall A", 10).Value!;

        var result = classroom.Update("  Hall B  ", Constants.Classroom.MinCapacity);

        result.IsSuccess.Should().BeTrue();
        classroom.Name.Should().Be("Hall B");
        classroom.Capacity.Should().Be(Constants.Classroom.MinCapacity);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_WithEmptyName_ReturnsFailureAndLeavesUnchanged(string name)
    {
        var classroom = Classroom.Create("Hall A", 10).Value!;

        var result = classroom.Update(name, 15);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.NameEmpty");
        classroom.Name.Should().Be("Hall A");
        classroom.Capacity.Should().Be(10);
    }

    [Fact]
    public void Update_WithNameTooLong_ReturnsFailureAndLeavesUnchanged()
    {
        var classroom = Classroom.Create("Hall A", 10).Value!;

        var result = classroom.Update(new string('A', Constants.Classroom.NameMaxLength + 1), 15);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.NameTooLong");
        classroom.Name.Should().Be("Hall A");
        classroom.Capacity.Should().Be(10);
    }

    [Fact]
    public void Update_WithCapacityBelowMin_ReturnsFailureAndLeavesUnchanged()
    {
        var classroom = Classroom.Create("Hall A", 10).Value!;

        var result = classroom.Update("Hall B", Constants.Classroom.MinCapacity - 1);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.InvalidCapacity");
        classroom.Name.Should().Be("Hall A");
        classroom.Capacity.Should().Be(10);
    }

    [Fact]
    public void Update_WithCapacityAboveMax_ReturnsFailureAndLeavesUnchanged()
    {
        var classroom = Classroom.Create("Hall A", 10).Value!;

        var result = classroom.Update("Hall B", Constants.Classroom.MaxCapacity + 1);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Classroom.InvalidCapacity");
        classroom.Name.Should().Be("Hall A");
        classroom.Capacity.Should().Be(10);
    }
}
