using API.BackgroundServices;
using Application.ExamSessionCommandsAndQueries.Commands.CompleteExpiredExamSessions;
using Application.Options;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Api.UnitTests.BackgroundServices;

public class ExamSessionExpiryBackgroundServiceTests
{
    [Fact]
    public async Task StartAsync_RunsCheckImmediatelyAndSwallowsExceptions()
    {
        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Any<CompleteExpiredExamSessionsCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var sp = Substitute.For<IServiceProvider>();
        sp.GetService(typeof(ISender)).Returns(sender);
        var scope = Substitute.For<IServiceScope>();
        scope.ServiceProvider.Returns(sp);
        var scopeFactory = Substitute.For<IServiceScopeFactory>();
        scopeFactory.CreateScope().Returns(scope);

        var service = new ExamSessionExpiryBackgroundService(
            scopeFactory,
            Options.Create(new ExamSessionExpiryOptions { IntervalMinutes = 60 }),
            NullLogger<ExamSessionExpiryBackgroundService>.Instance);

        using var cts = new CancellationTokenSource();
        await service.StartAsync(cts.Token);
        await Task.Delay(100);
        await service.StopAsync(CancellationToken.None);

        await sender.Received(1).Send(Arg.Any<CompleteExpiredExamSessionsCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WhenCommandReturnsFailure_StillStopsGracefully()
    {
        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Any<CompleteExpiredExamSessionsCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<int>(Error.Create("E", "M")));

        var sp = Substitute.For<IServiceProvider>();
        sp.GetService(typeof(ISender)).Returns(sender);
        var scope = Substitute.For<IServiceScope>();
        scope.ServiceProvider.Returns(sp);
        var scopeFactory = Substitute.For<IServiceScopeFactory>();
        scopeFactory.CreateScope().Returns(scope);

        var service = new ExamSessionExpiryBackgroundService(
            scopeFactory,
            Options.Create(new ExamSessionExpiryOptions { IntervalMinutes = 60 }),
            NullLogger<ExamSessionExpiryBackgroundService>.Instance);

        using var cts = new CancellationTokenSource();
        await service.StartAsync(cts.Token);
        await Task.Delay(100);
        await service.StopAsync(CancellationToken.None);

        await sender.Received(1).Send(Arg.Any<CompleteExpiredExamSessionsCommand>(), Arg.Any<CancellationToken>());
    }
}
