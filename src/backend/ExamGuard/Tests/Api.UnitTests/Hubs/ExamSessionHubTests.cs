using System.Security.Claims;
using API.Hubs;
using Application.AlertCommandsAndQueries.Queries.GetPendingAlertCount;
using Application.AlertCommandsAndQueries.Queries.IsUserAssignedToExamSession;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Api.UnitTests.Hubs;

public class ExamSessionHubTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly HubCallerContext _context = Substitute.For<HubCallerContext>();
    private readonly IGroupManager _groups = Substitute.For<IGroupManager>();

    private ExamSessionHub CreateHub(ClaimsPrincipal? user)
    {
        _context.ConnectionId.Returns("conn-1");
        _context.ConnectionAborted.Returns(CancellationToken.None);
        _context.User.Returns(user);
        return new ExamSessionHub(_mediator) { Context = _context, Groups = _groups };
    }

    private static ClaimsPrincipal UserWithId(Guid id) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())]));

    [Fact]
    public async Task JoinExamSession_WhenMissingClaim_ThrowsHubException()
    {
        var hub = CreateHub(new ClaimsPrincipal(new ClaimsIdentity()));
        await FluentActions.Invoking(() => hub.JoinExamSession(Guid.NewGuid())).Should().ThrowAsync<HubException>();
    }

    [Fact]
    public async Task JoinAndLeaveExamSession_WhenAssigned_UpdatesGroupMembership()
    {
        var sessionId = Guid.NewGuid();
        _mediator.Send(Arg.Any<IsUserAssignedToExamSessionQuery>(), Arg.Any<CancellationToken>()).Returns(true);
        var hub = CreateHub(UserWithId(Guid.NewGuid()));

        await hub.JoinExamSession(sessionId);
        await _groups.Received(1).AddToGroupAsync("conn-1", ExamSessionHubConstants.GetExamSessionGroupName(sessionId), CancellationToken.None);

        await hub.LeaveExamSession(sessionId);
        await _groups.Received(1).RemoveFromGroupAsync("conn-1", ExamSessionHubConstants.GetExamSessionGroupName(sessionId), CancellationToken.None);
    }

    [Fact]
    public async Task GetPendingAlertCount_WhenAssigned_ReturnsCount()
    {
        var sessionId = Guid.NewGuid();
        _mediator.Send(Arg.Any<IsUserAssignedToExamSessionQuery>(), Arg.Any<CancellationToken>()).Returns(true);
        _mediator.Send(Arg.Is<GetPendingAlertCountQuery>(q => q.ExamSessionId == sessionId), Arg.Any<CancellationToken>()).Returns(4);

        var count = await CreateHub(UserWithId(Guid.NewGuid())).GetPendingAlertCount(sessionId);

        count.Should().Be(4);
    }
}
