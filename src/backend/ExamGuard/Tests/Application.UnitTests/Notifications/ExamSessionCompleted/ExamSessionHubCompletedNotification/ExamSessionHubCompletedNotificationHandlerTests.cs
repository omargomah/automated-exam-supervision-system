using Application.IServices;
using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.ExamSessionCompleted.AlertHubExamSessionCompleted;
using Application.Notifications.ExamSessionCompleted.ExamSessionHubCompletedNotification;
using Domain.Interfaces.IRepositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Notifications.ExamSessionCompleted.ExamSessionHubCompletedNotification;

public class ExamSessionHubCompletedNotificationHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task WhenExamSessionHubThrows_AlertHubHandlerStillRuns()
    {
        var examSessionRepo = Substitute.For<IExamSessionRepository>();
        examSessionRepo
            .GetRecipientUserIdsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Guid>());

        var examSessionNotifier = Substitute.For<IExamSessionNotifier>();
        examSessionNotifier
            .NotifyExamSessionCompletedAsync(Arg.Any<ExamSessionCompletedDto>(), Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Simulated ExamSessionHub failure."));

        var alertNotifier = Substitute.For<IAlertNotifier>();

        var examSessionHandler = new ExamSessionHubCompletedNotificationHandler(
            examSessionRepo,
            examSessionNotifier,
            NullLogger<ExamSessionHubCompletedNotificationHandler>.Instance);
        var alertHubHandler = new AlertHubExamSessionCompletedNotificationHandler(
            examSessionRepo,
            alertNotifier,
            NullLogger<AlertHubExamSessionCompletedNotificationHandler>.Instance);

        var notification = new ExamSessionCompletedNotification(Guid.NewGuid(), "Physics Exam", NowUtc, "Expired");

        await examSessionHandler.Handle(notification, CancellationToken.None);
        await alertHubHandler.Handle(notification, CancellationToken.None);

        await alertNotifier.Received(1).NotifyExamSessionAlertsClearedAsync(
            Arg.Is<ExamSessionAlertsClearedDto>(d => d.ExamSessionId == notification.ExamSessionId),
            Arg.Any<IReadOnlyList<Guid>>(),
            Arg.Any<CancellationToken>());
    }
}
