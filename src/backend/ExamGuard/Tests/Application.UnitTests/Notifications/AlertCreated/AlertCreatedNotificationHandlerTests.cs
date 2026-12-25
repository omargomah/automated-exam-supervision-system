using Application.IServices;
using Application.Notifications.AlertCreated;
using Application.Notifications.PendingAlertsChanged;
using Domain.Interfaces.IRepositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Notifications.AlertCreated;

public class AlertCreatedNotificationHandlerTests
{
    private readonly IAlertEventRepository _alertRepo = Substitute.For<IAlertEventRepository>();
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();
    private readonly IAlertNotifier _alertNotifier = Substitute.For<IAlertNotifier>();
    private readonly IExamSessionNotifier _sessionNotifier = Substitute.For<IExamSessionNotifier>();

    private AlertCreatedNotificationHandler CreateHandler() => new(
        _alertRepo, _sessionRepo, _alertNotifier, _sessionNotifier,
        NullLogger<AlertCreatedNotificationHandler>.Instance);

    [Fact]
    public async Task Handle_WhenRecipientResolutionThrows_DoesNotCallNotifiers()
    {
        _sessionRepo.GetRecipientUserIdsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ThrowsAsync(new Exception("db"));

        await CreateHandler().Handle(new AlertCreatedNotification(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await _alertNotifier.DidNotReceiveWithAnyArgs().NotifyAlertCreatedAsync(default!, default!, default);
        await _sessionNotifier.DidNotReceiveWithAnyArgs().NotifyPendingAlertsIncreasedAsync(default!, default!, default);
    }

    [Fact]
    public async Task Handle_WhenAlertDtoNull_ReturnsWithoutNotifying()
    {
        var sessionId = Guid.NewGuid();
        _sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns([Guid.NewGuid()]);
        _alertRepo.GetAlertByIdAsync<AlertNotificationDto>(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((AlertNotificationDto?)null);

        await CreateHandler().Handle(new AlertCreatedNotification(Guid.NewGuid(), sessionId), CancellationToken.None);

        await _alertNotifier.DidNotReceiveWithAnyArgs().NotifyAlertCreatedAsync(default!, default!, default);
        await _sessionNotifier.DidNotReceiveWithAnyArgs().NotifyPendingAlertsIncreasedAsync(default!, default!, default);
    }

    [Fact]
    public async Task Handle_WhenAlertNotifierThrows_StillSendsPendingCountIncrease()
    {
        var sessionId = Guid.NewGuid();
        var alertId = Guid.NewGuid();
        var recipients = new[] { Guid.NewGuid() };
        var dto = new AlertNotificationDto(alertId, sessionId, null, "Hall A", "Math", "RfSpike", 80m, DateTime.UtcNow);
        _sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns(recipients);
        _alertRepo.GetAlertByIdAsync<AlertNotificationDto>(alertId, Arg.Any<CancellationToken>()).Returns(dto);
        _alertRepo.CountPendingBySessionAsync(sessionId, Arg.Any<CancellationToken>()).Returns(5);
        _alertNotifier.NotifyAlertCreatedAsync(dto, recipients, Arg.Any<CancellationToken>()).ThrowsAsync(new Exception("hub"));

        await CreateHandler().Handle(new AlertCreatedNotification(alertId, sessionId), CancellationToken.None);

        await _sessionNotifier.Received(1).NotifyPendingAlertsIncreasedAsync(
            Arg.Is<PendingAlertsChangedDto>(d => d.ExamSessionId == sessionId && d.PendingCount == 5),
            recipients,
            Arg.Any<CancellationToken>());
    }
}
