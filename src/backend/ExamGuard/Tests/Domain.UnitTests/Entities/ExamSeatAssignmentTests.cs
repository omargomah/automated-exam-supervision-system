using Domain.Entities;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class ExamSeatAssignmentTests
{
    [Fact]
    public void Create_WithValidInputs_SetsProperties()
    {
        var sessionId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();

        var result = ExamSeatAssignment.Create(sessionId, studentId, seatId, assignmentId);

        result.IsSuccess.Should().BeTrue();
        var assignment = result.Value!;
        assignment.Id.Should().Be(assignmentId);
        assignment.ExamSessionId.Should().Be(sessionId);
        assignment.StudentId.Should().Be(studentId);
        assignment.SeatId.Should().Be(seatId);
    }

    [Fact]
    public void Create_WithEmptyIds_ReturnsFailure()
    {
        ExamSeatAssignment.Create(Guid.Empty, Guid.NewGuid(), Guid.NewGuid())
            .Error!.Code.Should().Be("ExamSeatAssignment.EmptyExamSessionId");
        ExamSeatAssignment.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid())
            .Error!.Code.Should().Be("ExamSeatAssignment.EmptyStudentId");
        ExamSeatAssignment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty)
            .Error!.Code.Should().Be("ExamSeatAssignment.EmptySeatId");
    }

    [Fact]
    public void ReassignSeat_WithValidAndEmptySeatId_BehavesCorrectly()
    {
        var assignment = ExamSeatAssignment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value!;
        var originalSeat = assignment.SeatId;
        var newSeat = Guid.NewGuid();

        assignment.ReassignSeat(Guid.Empty).Error!.Code.Should().Be("ExamSeatAssignment.EmptySeatId");
        assignment.SeatId.Should().Be(originalSeat);

        assignment.ReassignSeat(newSeat).IsSuccess.Should().BeTrue();
        assignment.SeatId.Should().Be(newSeat);
    }
}
