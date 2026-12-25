using Application.IServices;
using Application.Notifications.AlertStatusChanged;
using Application.Notifications.PendingAlertsChanged;
using Application.UnitTests.Common;
using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Notifications.AlertStatusChanged;

[Collection(MapsterCollection.Name)]
public class AlertStatusChangedNotificationHandlerTests
{
    private readonly IAlertEventRepository _alertRepo = Substitute.For<IAlertEventRepository>();
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();
    private readonly IAlertNotifier _alertNotifier = Substitute.For<IAlertNotifier>();
    private readonly IExamSessionNotifier _sessionNotifier = Substitute.For<IExamSessionNotifier>();

    public AlertStatusChangedNotificationHandlerTests(MapsterTestFixture _) { }

    private AlertStatusChangedNotificationHandler CreateHandler() => new(
        _alertRepo, _sessionRepo, _alertNotifier, _sessionNotifier,
        NullLogger<AlertStatusChangedNotificationHandler>.Instance);

    [Fact]
    public async Task Handle_WhenTransitionFromPendingToConfirmed_DecreasesPendingCount()
    {
        var sessionId = Guid.NewGuid();
        var recipients = new[] { Guid.NewGuid() };
        _sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns(recipients);
        _alertRepo.CountPendingBySessionAsync(sessionId, Arg.Any<CancellationToken>()).Returns(3);

        await CreateHandler().Handle(
            new AlertStatusChangedNotification(Guid.NewGuid(), sessionId, AlertStatus.Pending, AlertStatus.Confirmed, Guid.NewGuid(), DateTime.UtcNow),
            CancellationToken.None);

        await _alertNotifier.Received(1).NotifyAlertStatusChangedAsync(Arg.Any<AlertStatusChangedDto>(), recipients, Arg.Any<CancellationToken>());
        await _sessionNotifier.Received(1).NotifyPendingAlertsDecreasedAsync(
            Arg.Is<PendingAlertsChangedDto>(d => d.ExamSessionId == sessionId && d.PendingCount == 3),
            recipients,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTransitionFromConfirmedToPending_IncreasesPendingCount()
    {
        var sessionId = Guid.NewGuid();
        var recipients = new[] { Guid.NewGuid() };
        _sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns(recipients);
        _alertRepo.CountPendingBySessionAsync(sessionId, Arg.Any<CancellationToken>()).Returns(4);

        await CreateHandler().Handle(
            new AlertStatusChangedNotification(Guid.NewGuid(), sessionId, AlertStatus.Confirmed, AlertStatus.Pending, Guid.NewGuid(), DateTime.UtcNow),
            CancellationToken.None);

        await _sessionNotifier.Received(1).NotifyPendingAlertsIncreasedAsync(
            Arg.Is<PendingAlertsChangedDto>(d => d.PendingCount == 4),
            recipients,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenPendingStateUnchanged_SkipsPendingCountNotification()
    {
        var sessionId = Guid.NewGuid();
        _sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns([Guid.NewGuid()]);

        await CreateHandler().Handle(
            new AlertStatusChangedNotification(Guid.NewGuid(), sessionId, AlertStatus.Confirmed, AlertStatus.Rejected, Guid.NewGuid(), DateTime.UtcNow),
            CancellationToken.None);

        await _sessionNotifier.DidNotReceiveWithAnyArgs().NotifyPendingAlertsIncreasedAsync(default!, default!, default);
        await _sessionNotifier.DidNotReceiveWithAnyArgs().NotifyPendingAlertsDecreasedAsync(default!, default!, default);
    }

    [Fact]
    public async Task Handle_WhenAlertNotifierThrows_StillSendsPendingCountNotification()
    {
        var sessionId = Guid.NewGuid();
        var recipients = new[] { Guid.NewGuid() };
        _sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns(recipients);
        _alertRepo.CountPendingBySessionAsync(sessionId, Arg.Any<CancellationToken>()).Returns(2);
        _alertNotifier.NotifyAlertStatusChangedAsync(Arg.Any<AlertStatusChangedDto>(), recipients, Arg.Any<CancellationToken>())
            .ThrowsAsync(new Exception("hub"));

        await CreateHandler().Handle(
            new AlertStatusChangedNotification(Guid.NewGuid(), sessionId, AlertStatus.Pending, AlertStatus.Rejected, Guid.NewGuid(), DateTime.UtcNow),
            CancellationToken.None);

        await _sessionNotifier.Received(1).NotifyPendingAlertsDecreasedAsync(Arg.Any<PendingAlertsChangedDto>(), recipients, Arg.Any<CancellationToken>());
    }
}
