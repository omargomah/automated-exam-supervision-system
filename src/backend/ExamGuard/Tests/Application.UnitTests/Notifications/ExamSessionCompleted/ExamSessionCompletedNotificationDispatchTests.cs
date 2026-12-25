using Application.IServices;
using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.ExamSessionCompleted.ExamSessionHubCompletedNotification;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.Notifications.ExamSessionCompleted;

public class ExamSessionCompletedNotificationDispatchTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task BothNotificationHandlers_AreInvoked_OnExamSessionCompleted()
    {
        var alertNotifier = Substitute.For<IAlertNotifier>();
        var examSessionNotifier = Substitute.For<IExamSessionNotifier>();
        var examSessionRepository = Substitute.For<IExamSessionRepository>();
        examSessionRepository
            .GetRecipientUserIdsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Guid>());

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(alertNotifier);
        services.AddSingleton(examSessionNotifier);
        services.AddSingleton(examSessionRepository);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ExamSessionHubCompletedNotificationHandler).Assembly));

        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();

        Guid sessionId = Guid.NewGuid();
        await publisher.Publish(new ExamSessionCompletedNotification(sessionId, "Math Exam", NowUtc, "Expired"));

        await alertNotifier.Received(1).NotifyExamSessionAlertsClearedAsync(
            Arg.Is<ExamSessionAlertsClearedDto>(d => d.ExamSessionId == sessionId),
            Arg.Any<IReadOnlyList<Guid>>(),
            Arg.Any<CancellationToken>());

        await examSessionNotifier.Received(1).NotifyExamSessionCompletedAsync(
            Arg.Is<ExamSessionCompletedDto>(d =>
                d.ExamSessionId == sessionId &&
                d.CompletedAtUtc == NowUtc &&
                d.Reason == "Expired"),
            Arg.Any<IReadOnlyList<Guid>>(),
            Arg.Any<CancellationToken>());
    }
}
