using Application.IServices;
using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.ExamSessionCompleted.AlertHubExamSessionCompleted;
using Application.Notifications.ExamSessionCompleted.ExamSessionHubCompletedNotification;
using Domain.Interfaces.IRepositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Notifications.ExamSessionCompleted.AlertHubExamSessionCompleted;

public class AlertHubExamSessionCompletedNotificationHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task WhenAlertHubThrows_ExamSessionHubHandlerStillRuns()
    {
        var examSessionRepo = Substitute.For<IExamSessionRepository>();
        examSessionRepo
            .GetRecipientUserIdsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Guid>());

        var alertNotifier = Substitute.For<IAlertNotifier>();
        alertNotifier
            .NotifyExamSessionAlertsClearedAsync(Arg.Any<ExamSessionAlertsClearedDto>(), Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Simulated AlertHub failure."));

        var examSessionNotifier = Substitute.For<IExamSessionNotifier>();

        var alertHubHandler = new AlertHubExamSessionCompletedNotificationHandler(
            examSessionRepo,
            alertNotifier,
            NullLogger<AlertHubExamSessionCompletedNotificationHandler>.Instance);
        var examSessionHandler = new ExamSessionHubCompletedNotificationHandler(
            examSessionRepo,
            examSessionNotifier,
            NullLogger<ExamSessionHubCompletedNotificationHandler>.Instance);

        var notification = new ExamSessionCompletedNotification(Guid.NewGuid(), "Chemistry Exam", NowUtc, "Expired");

        await alertHubHandler.Handle(notification, CancellationToken.None);
        await examSessionHandler.Handle(notification, CancellationToken.None);

        await examSessionNotifier.Received(1).NotifyExamSessionCompletedAsync(
            Arg.Is<ExamSessionCompletedDto>(d => d.ExamSessionId == notification.ExamSessionId),
            Arg.Any<IReadOnlyList<Guid>>(),
            Arg.Any<CancellationToken>());
    }
}
