using Domain.Entities;
using Domain.Enums;
using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Entities;

public class ExamSessionTests
{
    private static readonly DateTime BaseUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

    private static ExamSession CreateSession(
        DateTime? startUtc = null,
        DateTime? endUtc = null,
        string email = "staff@examguard.local") =>
        ExamSession.Create(
            "Midterm Exam",
            startUtc ?? BaseUtc,
            endUtc ?? BaseUtc.AddHours(2),
            Guid.NewGuid(),
            Guid.NewGuid(),
            email).Value!;

    private static ApplicationUser CreateProctor(string email = "proctor@examguard.local") =>
        ApplicationUser.Create("Test", "Proctor", email).Value!;

    [Fact]
    public void Create_WithValidInputs_TrimsTitleAndStartsScheduled()
    {
        var creatorId = Guid.NewGuid();
        var classroomId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        var result = ExamSession.Create("  Math Midterm  ", BaseUtc, BaseUtc.AddHours(2), creatorId, classroomId, "  staff@examguard.local  ", sessionId);

        result.IsSuccess.Should().BeTrue();
        var session = result.Value!;
        session.Id.Should().Be(sessionId);
        session.Title.Should().Be("Math Midterm");
        session.Status.Should().Be(ExamSessionStatus.Scheduled);
        session.ClassroomStaffEmail.Should().Be("staff@examguard.local");
        session.CreatedById.Should().Be(creatorId);
        session.ClassroomId.Should().Be(classroomId);
    }

    [Fact]
    public void Create_WithInvalidEmail_ReturnsFailure()
    {
        var result = ExamSession.Create("Math", BaseUtc, BaseUtc.AddHours(1), Guid.NewGuid(), Guid.NewGuid(), "bad-email");

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Email.InvalidFormat");
    }

    [Fact]
    public void StateTransitions_StartPauseComplete_BehaveCorrectly()
    {
        var session = CreateSession();

        session.Pause().Error!.Code.Should().Be("ExamSession.NotActive");

        session.Start().IsSuccess.Should().BeTrue();
        session.Status.Should().Be(ExamSessionStatus.Active);

        session.Pause().IsSuccess.Should().BeTrue();
        session.Status.Should().Be(ExamSessionStatus.Paused);

        session.Pause().Error!.Code.Should().Be("ExamSession.NotActive");

        session.Start().IsSuccess.Should().BeTrue();
        session.Status.Should().Be(ExamSessionStatus.Active);

        session.Complete().IsSuccess.Should().BeTrue();
        session.Status.Should().Be(ExamSessionStatus.Completed);

        session.Start().Error!.Code.Should().Be("ExamSession.AlreadyCompleted");
        session.Complete().Error!.Code.Should().Be("ExamSession.AlreadyCompleted");
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    public void CompleteIfExpired_AtBoundaryAndAroundEndTime_ReturnsExpected(int minutesOffset, bool expected)
    {
        var session = CreateSession(BaseUtc.AddHours(-2), BaseUtc);
        session.Start();

        var completed = session.CompleteIfExpired(BaseUtc.AddMinutes(minutesOffset));

        completed.Should().Be(expected);
        session.Status.Should().Be(expected ? ExamSessionStatus.Completed : ExamSessionStatus.Active);
    }

    [Fact]
    public void CompleteIfExpired_WhenAlreadyCompleted_ReturnsFalse()
    {
        var session = CreateSession(BaseUtc.AddHours(-2), BaseUtc);
        session.Complete();

        session.CompleteIfExpired(BaseUtc.AddMinutes(10)).Should().BeFalse();
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(60, false)]
    [InlineData(61, false)]
    public void StartIfDue_AroundStartAndEndBoundaries_ReturnsExpected(int minutesFromStart, bool expected)
    {
        var session = CreateSession(BaseUtc, BaseUtc.AddMinutes(60));

        var started = session.StartIfDue(BaseUtc.AddMinutes(minutesFromStart));

        started.Should().Be(expected);
        session.Status.Should().Be(expected ? ExamSessionStatus.Active : ExamSessionStatus.Scheduled);
    }

    [Fact]
    public void StartIfDue_WhenNotScheduled_ReturnsFalse()
    {
        var session = CreateSession(BaseUtc, BaseUtc.AddHours(1));
        session.Start();

        session.StartIfDue(BaseUtc.AddMinutes(5)).Should().BeFalse();
    }

    [Fact]
    public void Reschedule_ValidInvalidAndCompleted_BehavesCorrectly()
    {
        var session = CreateSession();

        session.Reschedule(BaseUtc.AddHours(2), BaseUtc.AddHours(2)).Error!.Code.Should().Be("ExamSession.InvalidSchedule");
        session.Reschedule(BaseUtc.AddHours(3), BaseUtc.AddHours(2)).Error!.Code.Should().Be("ExamSession.InvalidSchedule");

        session.Reschedule(BaseUtc.AddHours(4), BaseUtc.AddHours(6)).IsSuccess.Should().BeTrue();
        session.StartTime.Should().Be(BaseUtc.AddHours(4));
        session.EndTime.Should().Be(BaseUtc.AddHours(6));

        session.Complete();
        session.Reschedule(BaseUtc.AddHours(7), BaseUtc.AddHours(8)).Error!.Code.Should().Be("ExamSession.AlreadyCompleted");
    }

    [Fact]
    public void UpdateTitle_ValidBlankAndTooLong_BehavesCorrectly()
    {
        var session = CreateSession();

        session.UpdateTitle("   ").Error!.Code.Should().Be("ExamSession.TitleEmpty");
        session.UpdateTitle(new string('T', Constants.ExamSession.TitleMaxLength + 1)).Error!.Code.Should().Be("ExamSession.TitleTooLong");

        session.UpdateTitle("  Final Exam  ").IsSuccess.Should().BeTrue();
        session.Title.Should().Be("Final Exam");
    }

    [Fact]
    public void UpdateClassroomStaffEmail_ValidAndInvalid_BehavesCorrectly()
    {
        var session = CreateSession();

        session.UpdateClassroomStaffEmail("invalid").Error!.Code.Should().Be("Email.InvalidFormat");
        session.UpdateClassroomStaffEmail("  newstaff@examguard.local  ").IsSuccess.Should().BeTrue();
        session.ClassroomStaffEmail.Should().Be("newstaff@examguard.local");
    }

    [Fact]
    public void AddProctor_NullCompletedAndDuplicate_ReturnsFailure()
    {
        var session = CreateSession();
        var proctor = CreateProctor();

        session.AddProctor(null!).Error!.Code.Should().Be("ExamSession.ProctorNull");

        session.AddProctor(proctor).IsSuccess.Should().BeTrue();
        session.Proctors.Should().ContainSingle(p => p.Id == proctor.Id);

        session.AddProctor(proctor).Error!.Code.Should().Be("ExamSession.ProctorAlreadyAssigned");

        session.Complete();
        session.AddProctor(CreateProctor("other@examguard.local")).Error!.Code.Should().Be("ExamSession.AlreadyCompleted");
    }

    [Fact]
    public void AddProctor_AssignedToOverlappingActiveOtherSession_ReturnsScheduleConflict()
    {
        var session = CreateSession(BaseUtc, BaseUtc.AddHours(2));
        var otherSession = CreateSession(BaseUtc.AddHours(1), BaseUtc.AddHours(3));
        var proctor = CreateProctor();
        typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.ExamSessionId))!.SetValue(proctor, otherSession.Id);
        typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.ExamSession))!.SetValue(proctor, otherSession);

        var result = session.AddProctor(proctor);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.ProctorScheduleConflict");
    }

    [Fact]
    public void AddProctor_AssignedToNonOverlappingActiveOtherSession_ReturnsAlreadyAssignedToAnotherSession()
    {
        var session = CreateSession(BaseUtc, BaseUtc.AddHours(2));
        var otherSession = CreateSession(BaseUtc.AddHours(3), BaseUtc.AddHours(5));
        var proctor = CreateProctor();
        typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.ExamSessionId))!.SetValue(proctor, otherSession.Id);
        typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.ExamSession))!.SetValue(proctor, otherSession);

        var result = session.AddProctor(proctor);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.ProctorAlreadyAssignedToAnotherSession");
    }

    [Fact]
    public void AddProctor_AssignedToCompletedOtherSession_ReturnsSuccess()
    {
        var session = CreateSession(BaseUtc, BaseUtc.AddHours(2));
        var otherSession = CreateSession(BaseUtc, BaseUtc.AddHours(2));
        otherSession.Complete();
        var proctor = CreateProctor();
        typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.ExamSessionId))!.SetValue(proctor, otherSession.Id);
        typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.ExamSession))!.SetValue(proctor, otherSession);

        var result = session.AddProctor(proctor);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void AddProctor_AssignedToOtherSessionWithoutNavigation_ReturnsAlreadyAssignedToAnotherSession()
    {
        var session = CreateSession();
        var proctor = CreateProctor();
        typeof(ApplicationUser).GetProperty(nameof(ApplicationUser.ExamSessionId))!.SetValue(proctor, Guid.NewGuid());

        var result = session.AddProctor(proctor);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.ProctorAlreadyAssignedToAnotherSession");
    }
}
