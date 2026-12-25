using API.Requests;
using Api.UnitTests.Common;
using Application.AlertCommandsAndQueries.Commands.ReviewAlert;
using Application.Auth.CreateUserCommand;
using Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession;
using Application.ExamSessionCommandsAndQueries.Commands.CreateExamSession;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Application.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;
using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Domain.Enums;
using FluentAssertions;
using Mapster;

namespace Api.UnitTests.Mappings;

[Collection(MapsterCollection.Name)]
public class RegisterMapsterConfigurationsOfAPILayerTests
{
    private readonly MapsterTestFixture _fixture;

    public RegisterMapsterConfigurationsOfAPILayerTests(MapsterTestFixture fixture)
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
    public void Map_CreateExamSessionCommandDto_TrimsAndInjectsSupervisorId()
    {
        var supervisorId = Guid.NewGuid();
        var dto = new CreateExamSessionCommandDto("  Math  ", DateTime.UtcNow, DateTime.UtcNow.AddHours(1), Guid.NewGuid(), "  staff@examguard.local  ");

        var cmd = dto.BuildAdapter().AddParameters("SupervisorId", supervisorId).AdaptToType<CreateExamSessionCommand>();

        cmd.Title.Should().Be("Math");
        cmd.ClassroomStaffEmail.Should().Be("staff@examguard.local");
        cmd.SupervisorId.Should().Be(supervisorId);
    }

    [Fact]
    public void Map_CreateUserDto_TrimsAndInjectsUserRole()
    {
        var dto = new CreateUserDto("  a@b.com  ", "  Omar  ", "  Gomaa  ", "Pass123!", "Pass123!");

        var cmd = dto.BuildAdapter().AddParameters("UserRole", UserRole.Supervisor).AdaptToType<CreateUserCommand>();

        cmd.Email.Should().Be("a@b.com");
        cmd.FName.Should().Be("Omar");
        cmd.LName.Should().Be("Gomaa");
        cmd.UserRole.Should().Be(UserRole.Supervisor);
    }

    [Fact]
    public void Map_ProctorRequests_InjectProctorId()
    {
        var proctorId = Guid.NewGuid();
        var active = new GetProctorActiveExamSessionsRequest().BuildAdapter().AddParameters("ProctorId", proctorId).AdaptToType<GetProctorActiveExamSessionsQuery>();
        var pending = new GetProctorPendingAlertsRequest().BuildAdapter().AddParameters("ProctorId", proctorId).AdaptToType<GetProctorPendingAlertsQuery>();

        active.ProctorId.Should().Be(proctorId);
        pending.ProctorId.Should().Be(proctorId);
    }

    [Fact]
    public void Map_UpdateAlertStatusRequest_InjectsIdsAndMapsNote()
    {
        var alertId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var req = new UpdateAlertStatusRequest(AlertStatus.Confirmed, "checked");

        var cmd = req.BuildAdapter().AddParameters("AlertId", alertId).AddParameters("ReviewerId", reviewerId).AdaptToType<ReviewAlertCommand>();

        cmd.AlertId.Should().Be(alertId);
        cmd.ReviewerId.Should().Be(reviewerId);
        cmd.Status.Should().Be(AlertStatus.Confirmed);
        cmd.ReviewerNote.Should().Be("checked");
    }

    [Fact]
    public void Map_ListOfSeatDto_InjectsClassroomId()
    {
        var classroomId = Guid.NewGuid();
        var seats = new List<SeatDto> { new(0, 0, 1) };

        var cmd = seats.BuildAdapter().AddParameters("ClassroomId", classroomId).AdaptToType<AddSeatsToClassroomCommand>();

        cmd.ClassroomId.Should().Be(classroomId);
        cmd.Seats.Should().HaveCount(1);
    }

    [Fact]
    public void Map_AddProctorToExamSessionRequest_InjectsExamSessionId()
    {
        var sessionId = Guid.NewGuid();
        var proctorId = Guid.NewGuid();

        var cmd = new AddProctorToExamSessionRequest(proctorId).BuildAdapter().AddParameters("ExamSessionId", sessionId).AdaptToType<AddProctorToExamSessionCommand>();

        cmd.ExamSessionId.Should().Be(sessionId);
        cmd.ProctorId.Should().Be(proctorId);
    }

    [Fact]
    public void Map_IngestTelemetryRequest_InjectsRemoteIpAddress()
    {
        var req = new IngestTelemetryRequest(Guid.NewGuid().ToString(), "hash", 0.5, 0.2, 0.1, 1, 1.0, 2, 0, -50);

        var cmd = req.BuildAdapter().AddParameters("RemoteIpAddress", "10.0.0.5").AdaptToType<IngestTelemetryCommand>();

        cmd.RemoteIpAddress.Should().Be("10.0.0.5");
        cmd.HashKey.Should().Be("hash");
    }
}
