using API.Hubs;
using API.Services;
using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.PendingAlertsChanged;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Api.UnitTests.Services;

public class SignalRExamSessionNotifierTests
{
    private readonly IHubContext<ExamSessionHub, IExamSessionClient> _hubContext = Substitute.For<IHubContext<ExamSessionHub, IExamSessionClient>>();
    private readonly IHubClients<IExamSessionClient> _clients = Substitute.For<IHubClients<IExamSessionClient>>();
    private readonly IExamSessionClient _client = Substitute.For<IExamSessionClient>();

    public SignalRExamSessionNotifierTests()
    {
        _hubContext.Clients.Returns(_clients);
        _clients.Users(Arg.Any<IReadOnlyList<string>>()).Returns(_client);
    }

    [Fact]
    public async Task NotifyMethods_WhenNoRecipients_DoNotInvokeClient()
    {
        var notifier = new SignalRExamSessionNotifier(_hubContext);

        await notifier.NotifyExamSessionCompletedAsync(new ExamSessionCompletedDto(Guid.NewGuid(), DateTime.UtcNow, "Expired"), []);
        await notifier.NotifyExamSessionStartedAsync(new GetProctorActiveExamSessionsResponse(Guid.NewGuid(), "M", "H", 1, 0), []);
        await notifier.NotifyPendingAlertsIncreasedAsync(new PendingAlertsChangedDto(Guid.NewGuid(), 1), []);
        await notifier.NotifyPendingAlertsDecreasedAsync(new PendingAlertsChangedDto(Guid.NewGuid(), 0), []);

        await _client.DidNotReceiveWithAnyArgs().ExamSessionCompleted(default!);
        await _client.DidNotReceiveWithAnyArgs().ExamSessionStarted(default!);
        await _client.DidNotReceiveWithAnyArgs().PendingAlertsIncreased(default!);
        await _client.DidNotReceiveWithAnyArgs().PendingAlertsDecreased(default!);
    }

    [Fact]
    public async Task NotifyMethods_WithRecipients_InvokeExpectedClientMethods()
    {
        var notifier = new SignalRExamSessionNotifier(_hubContext);
        var recipients = new[] { Guid.NewGuid() };

        var completed = new ExamSessionCompletedDto(Guid.NewGuid(), DateTime.UtcNow, "Expired");
        await notifier.NotifyExamSessionCompletedAsync(completed, recipients);
        await _client.Received(1).ExamSessionCompleted(completed);

        var started = new GetProctorActiveExamSessionsResponse(Guid.NewGuid(), "M", "H", 1, 0);
        await notifier.NotifyExamSessionStartedAsync(started, recipients);
        await _client.Received(1).ExamSessionStarted(started);

        var increased = new PendingAlertsChangedDto(Guid.NewGuid(), 2);
        await notifier.NotifyPendingAlertsIncreasedAsync(increased, recipients);
        await _client.Received(1).PendingAlertsIncreased(increased);

        var decreased = new PendingAlertsChangedDto(Guid.NewGuid(), 1);
        await notifier.NotifyPendingAlertsDecreasedAsync(decreased, recipients);
        await _client.Received(1).PendingAlertsDecreased(decreased);
    }
}
