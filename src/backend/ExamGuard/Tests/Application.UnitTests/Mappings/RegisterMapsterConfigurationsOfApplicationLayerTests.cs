using Application.AlertCommandsAndQueries.Queries.GetAlertDetails;
using Application.Auth.CreateUserCommand;
using Application.ExamSessionCommandsAndQueries.Queries.GetAllExamSessions;
using Application.Notifications.AlertCreated;
using Application.Notifications.AlertStatusChanged;
using Application.ProctorCommandsAndQueries.Queries.GetAllProctors;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Mapster;

namespace Application.UnitTests.Mappings;

[Collection(MapsterCollection.Name)]
public class RegisterMapsterConfigurationsOfApplicationLayerTests
{
    private readonly MapsterTestFixture _fixture;
    private static readonly DateTime NowUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

    public RegisterMapsterConfigurationsOfApplicationLayerTests(MapsterTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void GlobalSettings_CompilesWithoutErrors()
    {
        var act = () => _fixture.Config.Compile();
        act.Should().NotThrow();
    }

    [Fact]
    public void Map_ApplicationUserToCreateUserCommandResponse_UsesUserRoleParameter()
    {
        var user = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local").Value!;

        var result = user.BuildAdapter()
            .AddParameters("UserRole", UserRole.Proctor)
            .AdaptToType<CreateUserCommandResponse>();

        result.Email.Should().Be("omar@examguard.local");
        result.FName.Should().Be("Omar");
        result.LName.Should().Be("Gomaa");
        result.UserRole.Should().Be(UserRole.Proctor);
    }

    [Fact]
    public void Map_ApplicationUserToGetAllProctorResponse_FormatsFullName()
    {
        var user = ApplicationUser.Create("Omar", "Gomaa", "omar@examguard.local").Value!;

        var result = _fixture.Mapper.Map<GetAllProctorResponse>(user);

        result.Id.Should().Be(user.Id);
        result.Email.Should().Be("omar@examguard.local");
        result.Name.Should().Be("Omar Gomaa");
    }

    [Fact]
    public void Map_ExamSessionToGetAllExamSessionsResponse_MapsSupervisorAndClassroom()
    {
        var supervisor = ApplicationUser.Create("Sara", "Ali", "sara@examguard.local").Value!;
        var classroom = Classroom.Create("Hall A", 20).Value!;
        var session = ExamSession.Create("Physics", NowUtc, NowUtc.AddHours(2), supervisor.Id, classroom.Id, "staff@examguard.local").Value!;
        typeof(ExamSession).GetProperty(nameof(ExamSession.CreatedBy))!.SetValue(session, supervisor);
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(session, classroom);

        var result = _fixture.Mapper.Map<GetAllExamSessionsResponse>(session);

        result.ExamSessionId.Should().Be(session.Id);
        result.ExamSessionTitle.Should().Be("Physics");
        result.SupervisorName.Should().Be("Sara Ali");
        result.ClassroomName.Should().Be("Hall A");
        result.ClassroomStaffEmail.Should().Be("staff@examguard.local");
    }

    [Fact]
    public void Map_ExamSessionToGetProctorActiveExamSessionsResponse_MapsCounts()
    {
        var classroom = Classroom.Create("Hall B", 20).Value!;
        var session = ExamSession.Create("Math", NowUtc, NowUtc.AddHours(2), Guid.NewGuid(), classroom.Id, "staff@examguard.local").Value!;
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(session, classroom);

        var result = _fixture.Mapper.Map<GetProctorActiveExamSessionsResponse>(session);

        result.ExamSessionId.Should().Be(session.Id);
        result.SessionTitle.Should().Be("Math");
        result.ClassroomName.Should().Be("Hall B");
        result.NumberOfStudents.Should().Be(0);
        result.NumberOfAlerts.Should().Be(0);
    }

    [Fact]
    public void Map_CameraAlertToPendingAndNotificationAndDetailsDtos_MapsStudentAndMedia()
    {
        var classroom = Classroom.Create("Hall C", 20).Value!;
        var session = ExamSession.Create("Bio", NowUtc, NowUtc.AddHours(2), Guid.NewGuid(), classroom.Id, "staff@examguard.local").Value!;
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(session, classroom);
        var student = Student.Create("Ali", "Nour", "12345", "https://cdn/s.jpg", "students/1").Value!;
        var alert = CameraAlert.Create(Guid.NewGuid(), student.Id, session.Id, VideoAlertType.LookingAway, 88.5m, "https://cdn/v.mp4", "videos/1").Value!;
        typeof(AlertEvent).GetProperty(nameof(AlertEvent.ExamSession))!.SetValue(alert, session);
        typeof(CameraAlert).GetProperty(nameof(CameraAlert.Student))!.SetValue(alert, student);

        var pending = _fixture.Mapper.Map<AlertEvent, GetProctorPendingAlertsResponse>(alert);
        pending.AlertId.Should().Be(alert.Id);
        pending.StudentName.Should().Be("Ali Nour");
        pending.RoomName.Should().Be("Hall C");
        pending.AlertType.Should().Be(nameof(VideoAlertType.LookingAway));

        var notification = _fixture.Mapper.Map<AlertEvent, AlertNotificationDto>(alert);
        notification.AlertId.Should().Be(alert.Id);
        notification.StudentName.Should().Be("Ali Nour");

        var details = _fixture.Mapper.Map<CameraAlertDetailsDto>(alert);
        details.StudentImageUrl.Should().Be("https://cdn/s.jpg");
        details.EvidenceVideoUrl.Should().Be("https://cdn/v.mp4");
        details.ClassroomName.Should().Be("Hall C");
    }

    [Fact]
    public void Map_TelemetryAlertToPendingAndNotificationAndDetailsDtos_MapsTelemetryFields()
    {
        var classroom = Classroom.Create("Hall D", 20).Value!;
        var session = ExamSession.Create("Chem", NowUtc, NowUtc.AddHours(2), Guid.NewGuid(), classroom.Id, "staff@examguard.local").Value!;
        typeof(ExamSession).GetProperty(nameof(ExamSession.Classroom))!.SetValue(session, classroom);
        var alert = TelemetryAlert.Create(Guid.NewGuid(), session.Id, TelemetryAlertType.RfSpike, 77m, 1.5m, 0.2m, true, 4, 2).Value!;
        typeof(AlertEvent).GetProperty(nameof(AlertEvent.ExamSession))!.SetValue(alert, session);

        var pending = _fixture.Mapper.Map<AlertEvent, GetProctorPendingAlertsResponse>(alert);
        pending.StudentName.Should().BeNull();
        pending.AlertType.Should().Be(nameof(TelemetryAlertType.RfSpike));

        var details = _fixture.Mapper.Map<TelemetryAlertDetailsDto>(alert);
        details.ClassroomName.Should().Be("Hall D");
        details.RfLevel.Should().Be(1.5m);
        details.SoundLevel.Should().Be(0.2m);
        details.BleDeviceCount.Should().Be(4);
        details.SuspiciousApCount.Should().Be(2);
    }

    [Fact]
    public void Map_AlertStatusChangedNotificationToDto_MapsAllProperties()
    {
        var notif = new AlertStatusChangedNotification(Guid.NewGuid(), Guid.NewGuid(), AlertStatus.Pending, AlertStatus.Confirmed, Guid.NewGuid(), NowUtc);

        var dto = notif.Adapt<AlertStatusChangedDto>();

        dto.AlertId.Should().Be(notif.AlertId);
        dto.ExamSessionId.Should().Be(notif.ExamSessionId);
        dto.NewStatus.Should().Be(AlertStatus.Confirmed);
        dto.ReviewedById.Should().Be(notif.ReviewedById);
        dto.ReviewedAt.Should().Be(NowUtc);
    }
}
