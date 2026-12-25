using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Infrastructure.UnitTests.Common;

namespace Infrastructure.UnitTests.Persistence.Repositories;

public class CustomRepositoryQueriesTests
{
    private static readonly DateTime BaseUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);
    private static string Hash(char c) => new(c, 64);

    [Fact]
    public async Task ClassroomRepository_CustomQueries_WorkAsExpected()
    {
        using var factory = new SqliteDbContextFactory();
        await using var ctx = factory.CreateContext();
        var repo = new ClassroomRepository(ctx);
        var room = Classroom.Create("Hall A", 10).Value!;
        var seat = Seat.Create(room.Id, 0, 0, 1).Value!;
        var cam = Camera.Create(room.Id, Hash('a')).Value!;
        ctx.AddRange(room, seat, cam);
        await ctx.SaveChangesAsync();

        (await repo.GetByNameAsync("Hall A"))!.Id.Should().Be(room.Id);
        (await repo.IsClassRoomExist(room.Id)).Should().BeTrue();
        (await repo.IsNameUniqueAsync("Hall A")).Should().BeFalse();
        (await repo.IsNameUniqueAsync("Hall B")).Should().BeTrue();
        (await repo.GetWithSeatsAsync(room.Id))!.Seats.Should().ContainSingle(s => s.Id == seat.Id);
        (await repo.GetWithDevicesAsync(room.Id))!.Devices.Should().ContainSingle(d => d.Id == cam.Id);
    }

    [Fact]
    public async Task SeatStudentAndAssignmentRepositories_CustomQueries_WorkAsExpected()
    {
        using var factory = new SqliteDbContextFactory();
        await using var ctx = factory.CreateContext();
        var room = Classroom.Create("Hall A", 10).Value!;
        var sup = ApplicationUser.Create("Sara", "Ali", "sara@examguard.local").Value!;
        var seat1 = Seat.Create(room.Id, 0, 0, 1).Value!;
        var seat2 = Seat.Create(room.Id, 1, 0, 2).Value!;
        var student = Student.Create("Ali", "Hassan", "12345", "https://cdn/s.jpg", "students/1").Value!;
        var session = ExamSession.Create("Math", BaseUtc, BaseUtc.AddHours(2), sup.Id, room.Id, "staff@examguard.local").Value!;
        var assignment = ExamSeatAssignment.Create(session.Id, student.Id, seat1.Id).Value!;
        ctx.AddRange(room, sup, seat1, seat2, student, session, assignment);
        await ctx.SaveChangesAsync();

        var seatRepo = new SeatRepository(ctx);
        (await seatRepo.GetSeatsByClassroomIdAsync(room.Id)).Select(s => s.Label).Should().Equal(1, 2);
        (await seatRepo.GetByClassroomAndLabelAsync(room.Id, 2))!.Id.Should().Be(seat2.Id);
        (await seatRepo.IsLabelUniqueInClassroomAsync(room.Id, 1)).Should().BeFalse();
        (await seatRepo.IsLabelUniqueInClassroomAsync(room.Id, 1, seat1.Id)).Should().BeTrue();

        var studentRepo = new StudentRepository(ctx);
        (await studentRepo.SearchByNameAsync("Hass")).Should().ContainSingle(s => s.Id == student.Id);
        (await studentRepo.GetStudentsByExamSessionAsync(session.Id)).Should().ContainSingle(s => s.Id == student.Id);
        (await studentRepo.IsStudentCodeUniqueAsync(" 12345 ")).Should().BeFalse();
        (await studentRepo.IsStudentCodeUniqueAsync("99999")).Should().BeTrue();

        var assignRepo = new ExamSeatAssignmentRepository(ctx);
        (await assignRepo.GetByExamSessionIdAsync(session.Id)).Should().ContainSingle(a => a.Student.Id == student.Id && a.Seat.Id == seat1.Id);
        (await assignRepo.GetBySessionAndStudentAsync(session.Id, student.Id))!.Id.Should().Be(assignment.Id);
        (await assignRepo.GetBySessionAndSeatAsync(session.Id, seat1.Id))!.Id.Should().Be(assignment.Id);
        (await assignRepo.IsSeatOccupiedAsync(session.Id, seat1.Id)).Should().BeTrue();
        (await assignRepo.IsSeatOccupiedAsync(session.Id, seat1.Id, assignment.Id)).Should().BeFalse();
        (await assignRepo.IsStudentAssignedAsync(session.Id, student.Id)).Should().BeTrue();
        (await assignRepo.IsStudentAssignedAsync(session.Id, student.Id, assignment.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task DeviceCameraTelemetryNodeRepositories_CustomQueries_WorkAsExpected()
    {
        using var factory = new SqliteDbContextFactory();
        await using var ctx = factory.CreateContext();
        var room = Classroom.Create("Hall A", 10).Value!;
        var seat = Seat.Create(room.Id, 0, 0, 1).Value!;
        var cam = Camera.Create(room.Id, Hash('c'), status: DeviceStatus.Online, gridRows: 2, gridColumns: 2, gridStartSeatId: seat.Id).Value!;
        var node = TelemetryNode.Create(room.Id, "AA:BB:CC:DD:EE:FF", Hash('n'), status: DeviceStatus.Online).Value!;
        ctx.AddRange(room, seat, cam, node);
        await ctx.SaveChangesAsync();

        var deviceRepo = new DeviceRepository(ctx);
        (await deviceRepo.GetByClassroomIdAsync(room.Id)).Should().HaveCount(2);
        (await deviceRepo.GetOnlineDevicesAsync()).Should().HaveCount(2);
        (await deviceRepo.GetByApiKeyHashAsync(Hash('c')))!.Id.Should().Be(cam.Id);

        var camRepo = new CameraRepository(ctx);
        (await camRepo.GetByClassroomIdAsync(room.Id)).Should().ContainSingle(c => c.Id == cam.Id);
        (await camRepo.GetOnlineCamerasAsync()).Should().ContainSingle(c => c.Id == cam.Id);
        (await camRepo.GetWithGridStartSeatAsync(cam.Id))!.GridStartSeat!.Id.Should().Be(seat.Id);

        var nodeRepo = new TelemetryNodeRepository(ctx);
        (await nodeRepo.GetByMacAddressAsync("AA:BB:CC:DD:EE:FF"))!.Id.Should().Be(node.Id);
        (await nodeRepo.GetByClassroomIdAsync(room.Id)).Should().ContainSingle(n => n.Id == node.Id);
        (await nodeRepo.GetOnlineNodesAsync()).Should().ContainSingle(n => n.Id == node.Id);
        (await nodeRepo.IsMacAddressUniqueAsync("AA:BB:CC:DD:EE:FF")).Should().BeFalse();
        (await nodeRepo.IsMacAddressUniqueAsync("AA:BB:CC:DD:EE:FF", node.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task ExamSessionAndAlertRepositories_CustomQueries_WorkAsExpected()
    {
        using var factory = new SqliteDbContextFactory();
        await using var ctx = factory.CreateContext();
        var room = Classroom.Create("Hall A", 10).Value!;
        var sup = ApplicationUser.Create("Sara", "Ali", "sara@examguard.local").Value!;
        var proctor = ApplicationUser.Create("Omar", "Nabil", "omar@examguard.local").Value!;
        var student = Student.Create("Ali", "Hassan", "12345", "https://cdn/s.jpg", "students/1").Value!;
        var cam = Camera.Create(room.Id, Hash('c')).Value!;
        var node = TelemetryNode.Create(room.Id, "AA:BB:CC:DD:EE:01", Hash('n')).Value!;

        var dueSession = ExamSession.Create("Due", BaseUtc.AddMinutes(-10), BaseUtc.AddMinutes(50), sup.Id, room.Id, "staff@examguard.local").Value!;
        dueSession.AddProctor(proctor);
        var activeSession = ExamSession.Create("Active", BaseUtc.AddHours(-2), BaseUtc.AddHours(-1), sup.Id, room.Id, "staff@examguard.local").Value!;
        activeSession.Start();

        var camAlert = CameraAlert.Create(cam.Id, student.Id, activeSession.Id, VideoAlertType.LookingAway, 85m, "https://cdn/v.mp4", "videos/1").Value!;
        var telAlert = TelemetryAlert.Create(node.Id, activeSession.Id, TelemetryAlertType.RfSpike, 80m, 1.5m, 0.2m, true).Value!;
        var audit = AuditLog.Create("Action", "ExamSession", activeSession.Id, "details", sup.Id).Value!;

        ctx.AddRange(room, sup, proctor, student, cam, node, dueSession, activeSession, camAlert, telAlert, audit);
        await ctx.SaveChangesAsync();

        var sessionRepo = new ExamSessionRepository(ctx);
        (await sessionRepo.GetWithDetailsAsync(dueSession.Id))!.Proctors.Should().ContainSingle(p => p.Id == proctor.Id);
        (await sessionRepo.GetByClassroomIdAsync(room.Id)).Should().HaveCount(2);
        (await sessionRepo.GetByStatusAsync(ExamSessionStatus.Scheduled)).Should().ContainSingle(s => s.Id == dueSession.Id);
        (await sessionRepo.GetActiveByClassroomIdAsync(room.Id))!.Id.Should().Be(activeSession.Id);
        (await sessionRepo.GetExpiredActiveSessionsAsync(BaseUtc)).Should().ContainSingle(s => s.Id == activeSession.Id);
        (await sessionRepo.GetDueScheduledSessionsAsync(BaseUtc)).Should().ContainSingle(s => s.Id == dueSession.Id);
        (await sessionRepo.IsClassRoomAvailableForSession(BaseUtc.AddHours(5), BaseUtc.AddHours(6), room.Id)).Should().BeTrue();
        (await sessionRepo.IsClassRoomAvailableForSession(BaseUtc, BaseUtc.AddMinutes(30), room.Id)).Should().BeFalse();
        (await sessionRepo.GetUpcomingSessionsAsync(BaseUtc.AddHours(-1))).Should().ContainSingle(s => s.Id == dueSession.Id);
        (await sessionRepo.IsUserAssignedToSessionAsync(proctor.Id, dueSession.Id)).Should().BeTrue();
        (await sessionRepo.IsUserAssignedToSessionAsync(sup.Id, dueSession.Id)).Should().BeTrue();
        (await sessionRepo.GetRecipientUserIdsAsync(dueSession.Id)).Should().BeEquivalentTo([sup.Id, proctor.Id]);
        (await sessionRepo.TryStartSessionAsync(dueSession.Id, BaseUtc)).Should().BeTrue();

        var alertRepo = new AlertEventRepository(ctx);
        (await alertRepo.GetByExamSessionIdAsync(activeSession.Id)).Should().HaveCount(2);
        (await alertRepo.GetByStatusAsync(AlertStatus.Pending)).Should().HaveCount(2);
        (await alertRepo.GetPendingAlertsBySessionAsync(activeSession.Id)).Should().HaveCount(2);
        (await alertRepo.IsAlertExistAndPending(camAlert.Id)).Should().BeTrue();
        (await alertRepo.CountPendingBySessionAsync(activeSession.Id)).Should().Be(2);

        var camAlertRepo = new CameraAlertRepository(ctx);
        (await camAlertRepo.GetByStudentIdAsync(student.Id)).Should().ContainSingle();
        (await camAlertRepo.GetByExamSessionIdAsync(activeSession.Id)).Should().ContainSingle();
        (await camAlertRepo.GetByCameraIdAsync(cam.Id)).Should().ContainSingle();
        (await camAlertRepo.GetByStatusAsync(AlertStatus.Pending)).Should().ContainSingle();
        (await camAlertRepo.GetPendingBySessionAsync(activeSession.Id)).Should().ContainSingle();

        var telAlertRepo = new TelemetryAlertRepository(ctx);
        (await telAlertRepo.GetByExamSessionIdAsync(activeSession.Id)).Should().ContainSingle();
        (await telAlertRepo.GetByTelemetryNodeIdAsync(node.Id)).Should().ContainSingle();
        (await telAlertRepo.GetByStatusAsync(AlertStatus.Pending)).Should().ContainSingle();
        (await telAlertRepo.GetPendingBySessionAsync(activeSession.Id)).Should().ContainSingle();
        (await telAlertRepo.HasRecentAlertAsync(node.Id, TelemetryAlertType.RfSpike, DateTime.UtcNow.AddMinutes(-5))).Should().BeTrue();

        var auditRepo = new AuditLogRepository(ctx);
        (await auditRepo.GetByUserIdAsync(sup.Id)).Should().ContainSingle();
        (await auditRepo.GetByEntityAsync("ExamSession", activeSession.Id)).Should().ContainSingle();
        (await auditRepo.GetRecentLogsAsync(5)).Should().ContainSingle();
    }

    [Fact]
    public async Task RefreshTokenAndUserRepositories_CustomQueries_WorkAsExpected()
    {
        using var factory = new SqliteDbContextFactory();
        await using var ctx = factory.CreateContext();
        var user = ApplicationUser.Create("Ali", "Omar", "ali@examguard.local").Value!;
        var identityUser = new Infrastructure.Identity.AppUser { Id = user.Id, Email = "ali@examguard.local", UserName = "ali@examguard.local" };
        var token = RefreshToken.Create(user.Id, DateTime.UtcNow.AddDays(1));
        ctx.AddRange(identityUser, user, token);
        await ctx.SaveChangesAsync();

        var tokenRepo = new RefreshTokenRepository(ctx);
        (await tokenRepo.GetRefreshTokenAsync(token.Token))!.Id.Should().Be(token.Id);
        await tokenRepo.DeleteRefreshTokensByUserIdAsync(user.Id);
        (await tokenRepo.GetRefreshTokenAsync(token.Token)).Should().BeNull();

        var userRepo = new ApplicationUserRepository(ctx);
        (await userRepo.GetByEmailAsync("ali@examguard.local"))!.Id.Should().Be(user.Id);
        (await userRepo.GetByEmailAsync("bad-email")).Should().BeNull();
        (await userRepo.GetUsersWithExamSessionByIdsAsync([user.Id])).Should().ContainSingle(u => u.Id == user.Id);
        (await userRepo.GetIdsOfAllProctorsAsync()).ToList().Should().BeEmpty();
    }
}
