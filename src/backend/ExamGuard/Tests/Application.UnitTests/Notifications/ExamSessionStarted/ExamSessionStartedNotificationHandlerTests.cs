using Application.IServices;
using Application.Notifications.ExamSessionStarted;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Domain.Interfaces.IRepositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Notifications.ExamSessionStarted;

public class ExamSessionStartedNotificationHandlerTests
{
    [Fact]
    public async Task Handle_WhenPayloadNull_SkipsNotification()
    {
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var notifier = Substitute.For<IExamSessionNotifier>();
        sessionRepo.GetSessionByIdAsync<GetProctorActiveExamSessionsResponse>(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((GetProctorActiveExamSessionsResponse?)null);

        await new ExamSessionStartedNotificationHandler(sessionRepo, notifier, NullLogger<ExamSessionStartedNotificationHandler>.Instance)
            .Handle(new ExamSessionStartedNotification(Guid.NewGuid()), CancellationToken.None);

        await notifier.DidNotReceiveWithAnyArgs().NotifyExamSessionStartedAsync(default!, default!, default);
    }

    [Fact]
    public async Task Handle_WhenPayloadFound_NotifiesRecipients()
    {
        var sessionId = Guid.NewGuid();
        var recipients = new[] { Guid.NewGuid() };
        var payload = new GetProctorActiveExamSessionsResponse(sessionId, "Math", "Hall A", 10, 0);
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var notifier = Substitute.For<IExamSessionNotifier>();
        sessionRepo.GetSessionByIdAsync<GetProctorActiveExamSessionsResponse>(sessionId, Arg.Any<CancellationToken>()).Returns(payload);
        sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns(recipients);

        await new ExamSessionStartedNotificationHandler(sessionRepo, notifier, NullLogger<ExamSessionStartedNotificationHandler>.Instance)
            .Handle(new ExamSessionStartedNotification(sessionId), CancellationToken.None);

        await notifier.Received(1).NotifyExamSessionStartedAsync(payload, recipients, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenNotifierThrows_SwallowsException()
    {
        var sessionId = Guid.NewGuid();
        var payload = new GetProctorActiveExamSessionsResponse(sessionId, "Math", "Hall A", 10, 0);
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var notifier = Substitute.For<IExamSessionNotifier>();
        sessionRepo.GetSessionByIdAsync<GetProctorActiveExamSessionsResponse>(sessionId, Arg.Any<CancellationToken>()).Returns(payload);
        sessionRepo.GetRecipientUserIdsAsync(sessionId, Arg.Any<CancellationToken>()).Returns([Guid.NewGuid()]);
        notifier.NotifyExamSessionStartedAsync(Arg.Any<GetProctorActiveExamSessionsResponse>(), Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new Exception("boom"));

        await new ExamSessionStartedNotificationHandler(sessionRepo, notifier, NullLogger<ExamSessionStartedNotificationHandler>.Instance)
            .Handle(new ExamSessionStartedNotification(sessionId), CancellationToken.None);
    }
}
