using Application.ExamSessionCommandsAndQueries.Commands.StartDueExamSessions;
using Application.Notifications.ExamSessionStarted;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.ExamSessionCommandsAndQueries.Commands.StartDueExamSessions;

public class StartDueExamSessionsCommandHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

    private static ExamSession Session(DateTime startUtc, DateTime endUtc, string title = "Exam") =>
        ExamSession.Create(title, startUtc, endUtc, Guid.NewGuid(), Guid.NewGuid(), "s@examguard.local").Value!;

    [Fact]
    public async Task Handle_WhenNoDueSessions_ReturnsZeroWithoutPublishing()
    {
        var repo = Substitute.For<IExamSessionRepository>();
        var publisher = Substitute.For<IPublisher>();
        repo.GetDueScheduledSessionsAsync(NowUtc, Arg.Any<CancellationToken>()).Returns(Array.Empty<ExamSession>());

        var result = await new StartDueExamSessionsCommandHandler(repo, publisher, new FixedTimeProvider(NowUtc), NullLogger<StartDueExamSessionsCommandHandler>.Instance)
            .Handle(new StartDueExamSessionsCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(0);
        await publisher.DidNotReceive().Publish(Arg.Any<ExamSessionStartedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTryStartSucceeds_IncrementsCountAndPublishes()
    {
        using var cts = new CancellationTokenSource();
        var due = Session(NowUtc.AddMinutes(-1), NowUtc.AddHours(1));
        var notYetDue = Session(NowUtc.AddMinutes(5), NowUtc.AddHours(1));
        var repo = Substitute.For<IExamSessionRepository>();
        var publisher = Substitute.For<IPublisher>();
        repo.GetDueScheduledSessionsAsync(NowUtc, cts.Token).Returns([due, notYetDue]);
        repo.TryStartSessionAsync(due.Id, NowUtc, cts.Token).Returns(true);

        var result = await new StartDueExamSessionsCommandHandler(repo, publisher, new FixedTimeProvider(NowUtc), NullLogger<StartDueExamSessionsCommandHandler>.Instance)
            .Handle(new StartDueExamSessionsCommand(), cts.Token);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(1);
        await publisher.Received(1).Publish(Arg.Is<ExamSessionStartedNotification>(n => n.ExamSessionId == due.Id), cts.Token);
    }

    [Fact]
    public async Task Handle_WhenTryStartReturnsFalse_SkipsPublishing()
    {
        var due = Session(NowUtc, NowUtc.AddHours(1));
        var repo = Substitute.For<IExamSessionRepository>();
        var publisher = Substitute.For<IPublisher>();
        repo.GetDueScheduledSessionsAsync(NowUtc, Arg.Any<CancellationToken>()).Returns([due]);
        repo.TryStartSessionAsync(due.Id, NowUtc, Arg.Any<CancellationToken>()).Returns(false);

        var result = await new StartDueExamSessionsCommandHandler(repo, publisher, new FixedTimeProvider(NowUtc), NullLogger<StartDueExamSessionsCommandHandler>.Instance)
            .Handle(new StartDueExamSessionsCommand(), CancellationToken.None);

        result.Value.Should().Be(0);
        await publisher.DidNotReceive().Publish(Arg.Any<ExamSessionStartedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenOneSessionThrows_ContinuesWithNextSession()
    {
        var first = Session(NowUtc, NowUtc.AddHours(1), "First");
        var second = Session(NowUtc, NowUtc.AddHours(1), "Second");
        var repo = Substitute.For<IExamSessionRepository>();
        var publisher = Substitute.For<IPublisher>();
        repo.GetDueScheduledSessionsAsync(NowUtc, Arg.Any<CancellationToken>()).Returns([first, second]);
        repo.TryStartSessionAsync(first.Id, NowUtc, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));
        repo.TryStartSessionAsync(second.Id, NowUtc, Arg.Any<CancellationToken>()).Returns(true);

        var result = await new StartDueExamSessionsCommandHandler(repo, publisher, new FixedTimeProvider(NowUtc), NullLogger<StartDueExamSessionsCommandHandler>.Instance)
            .Handle(new StartDueExamSessionsCommand(), CancellationToken.None);

        result.Value.Should().Be(1);
        await publisher.Received(1).Publish(Arg.Is<ExamSessionStartedNotification>(n => n.ExamSessionId == second.Id), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenCanceledDuringStart_RethrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var due = Session(NowUtc, NowUtc.AddHours(1));
        var repo = Substitute.For<IExamSessionRepository>();
        var publisher = Substitute.For<IPublisher>();
        repo.GetDueScheduledSessionsAsync(NowUtc, cts.Token).Returns([due]);
        repo.TryStartSessionAsync(due.Id, NowUtc, cts.Token).ThrowsAsync(new OperationCanceledException(cts.Token));

        var act = () => new StartDueExamSessionsCommandHandler(repo, publisher, new FixedTimeProvider(NowUtc), NullLogger<StartDueExamSessionsCommandHandler>.Instance)
            .Handle(new StartDueExamSessionsCommand(), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
