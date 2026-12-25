using System.Security.Claims;
using API.Hubs;
using Application.AlertCommandsAndQueries.Queries.GetAlertsSince;
using Application.AlertCommandsAndQueries.Queries.IsUserAssignedToExamSession;
using Application.Notifications.AlertCreated;
using Domain.Enums;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Api.UnitTests.Hubs;

public class AlertHubTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly HubCallerContext _context = Substitute.For<HubCallerContext>();
    private readonly IGroupManager _groups = Substitute.For<IGroupManager>();

    private AlertHub CreateHub(ClaimsPrincipal? user)
    {
        _context.ConnectionId.Returns("conn-1");
        _context.ConnectionAborted.Returns(CancellationToken.None);
        _context.User.Returns(user);
        return new AlertHub(_mediator) { Context = _context, Groups = _groups };
    }

    private static ClaimsPrincipal UserWithId(Guid id, string? role = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, id.ToString()) };
        if (role is not null) claims.Add(new Claim(ClaimTypes.Role, role));
        return new ClaimsPrincipal(new ClaimsIdentity(claims));
    }

    [Fact]
    public async Task JoinExamSession_WhenUnauthenticated_ThrowsHubException()
    {
        var hub = CreateHub(null);
        await FluentActions.Invoking(() => hub.JoinExamSession(Guid.NewGuid())).Should().ThrowAsync<HubException>();
    }

    [Fact]
    public async Task JoinExamSession_WhenUnassigned_ThrowsHubException()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        _mediator.Send(Arg.Is<IsUserAssignedToExamSessionQuery>(q => q.UserId == userId && q.ExamSessionId == sessionId), Arg.Any<CancellationToken>()).Returns(false);

        await FluentActions.Invoking(() => CreateHub(UserWithId(userId)).JoinExamSession(sessionId)).Should().ThrowAsync<HubException>();
    }

    [Fact]
    public async Task JoinAndLeaveExamSession_WhenAssigned_UpdatesGroupMembership()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        _mediator.Send(Arg.Any<IsUserAssignedToExamSessionQuery>(), Arg.Any<CancellationToken>()).Returns(true);
        var hub = CreateHub(UserWithId(userId, nameof(UserRole.ExamAdmin)));

        await hub.JoinExamSession(sessionId);
        await _groups.Received(1).AddToGroupAsync("conn-1", AlertHubConstants.GetExamSessionGroupName(sessionId), CancellationToken.None);

        await hub.LeaveExamSession(sessionId);
        await _groups.Received(1).RemoveFromGroupAsync("conn-1", AlertHubConstants.GetExamSessionGroupName(sessionId), CancellationToken.None);
    }

    [Fact]
    public async Task GetMissedAlerts_WhenAssigned_ReturnsAlertsFromMediator()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var expected = new List<AlertNotificationDto> { new(Guid.NewGuid(), sessionId, null, "H", "M", "RfSpike", 80m, DateTime.UtcNow) };
        _mediator.Send(Arg.Any<IsUserAssignedToExamSessionQuery>(), Arg.Any<CancellationToken>()).Returns(true);
        _mediator.Send(Arg.Any<GetAlertsSinceQuery>(), Arg.Any<CancellationToken>()).Returns(expected);

        var result = await CreateHub(UserWithId(userId)).GetMissedAlerts(sessionId, DateTime.UtcNow.AddMinutes(-5));

        result.Should().BeSameAs(expected);
    }
}
