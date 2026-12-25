using API.Hubs;
using API.Services;
using Application.Notifications.AlertCreated;
using Application.Notifications.AlertStatusChanged;
using Application.Notifications.ExamSessionCompleted;
using Domain.Enums;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Api.UnitTests.Services;

public class SignalRAlertNotifierTests
{
    private readonly IHubContext<AlertHub> _hubContext = Substitute.For<IHubContext<AlertHub>>();
    private readonly IHubClients _clients = Substitute.For<IHubClients>();
    private readonly IClientProxy _proxy = Substitute.For<IClientProxy>();

    public SignalRAlertNotifierTests()
    {
        _hubContext.Clients.Returns(_clients);
        _clients.Users(Arg.Any<IReadOnlyList<string>>()).Returns(_proxy);
    }

    [Fact]
    public async Task NotifyAlertCreatedAsync_WhenNoRecipients_DoesNotSend()
    {
        var notifier = new SignalRAlertNotifier(_hubContext);
        var dto = new AlertNotificationDto(Guid.NewGuid(), Guid.NewGuid(), null, "Hall A", "Math", "RfSpike", 80m, DateTime.UtcNow);

        await notifier.NotifyAlertCreatedAsync(dto, []);

        await _proxy.DidNotReceiveWithAnyArgs().SendCoreAsync(default!, default!, default);
    }

    [Fact]
    public async Task NotifyAllEvents_WithRecipients_SendsExpectedEventNames()
    {
        var notifier = new SignalRAlertNotifier(_hubContext);
        var userId = Guid.NewGuid();
        var recipients = new[] { userId };

        var created = new AlertNotificationDto(Guid.NewGuid(), Guid.NewGuid(), null, "Hall A", "Math", "RfSpike", 80m, DateTime.UtcNow);
        await notifier.NotifyAlertCreatedAsync(created, recipients);
        await _proxy.Received(1).SendCoreAsync(AlertHubConstants.AlertCreatedEvent, Arg.Any<object?[]>(), Arg.Any<CancellationToken>());

        var status = new AlertStatusChangedDto(Guid.NewGuid(), Guid.NewGuid(), AlertStatus.Confirmed, Guid.NewGuid(), DateTime.UtcNow);
        await notifier.NotifyAlertStatusChangedAsync(status, recipients);
        await _proxy.Received(1).SendCoreAsync(AlertHubConstants.AlertStatusChangedEvent, Arg.Any<object?[]>(), Arg.Any<CancellationToken>());

        var cleared = new ExamSessionAlertsClearedDto(Guid.NewGuid());
        await notifier.NotifyExamSessionAlertsClearedAsync(cleared, recipients);
        await _proxy.Received(1).SendCoreAsync(AlertHubConstants.ExamSessionAlertsClearedEvent, Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }
}
