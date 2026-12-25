using Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert;
using Application.Notifications.AlertCreated;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using FluentAssertions;
using MediatR;
using NSubstitute;

namespace Application.UnitTests.AlertCommandsAndQueries.Commands.CreateTelemetryAlert;

public class CreateTelemetryAlertCommandHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);
    private readonly ITelemetryAlertRepository _alertRepo = Substitute.For<ITelemetryAlertRepository>();
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPublisher _publisher = Substitute.For<IPublisher>();

    private CreateTelemetryAlertCommandHandler CreateHandler() => new(
        _alertRepo, _sessionRepo, _unitOfWork, _publisher, new FixedTimeProvider(NowUtc));

    private static ExamSession ActiveSession(DateTime endUtc)
    {
        var session = ExamSession.Create("Math", NowUtc.AddHours(-1), endUtc, Guid.NewGuid(), Guid.NewGuid(), "s@examguard.local").Value!;
        session.Start();
        return session;
    }

    private static CreateTelemetryAlertCommand ValidCommand(Guid sessionId, Guid? deviceId = null) =>
        new(deviceId ?? Guid.NewGuid(), sessionId, TelemetryAlertType.RfSpike, 80m, 1.2m, 0.3m, true, 2, 1);

    [Fact]
    public async Task Handle_WhenSessionNotFound_ReturnsFailure()
    {
        _sessionRepo.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((ExamSession?)null);

        var result = await CreateHandler().Handle(ValidCommand(Guid.NewGuid()), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.NotFound");
    }

    [Fact]
    public async Task Handle_WhenSessionNotActive_ReturnsFailure()
    {
        var scheduled = ExamSession.Create("Math", NowUtc, NowUtc.AddHours(1), Guid.NewGuid(), Guid.NewGuid(), "s@examguard.local").Value!;
        _sessionRepo.GetAsync(scheduled.Id, Arg.Any<CancellationToken>()).Returns(scheduled);

        var result = await CreateHandler().Handle(ValidCommand(scheduled.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.NotActive");
    }

    [Fact]
    public async Task Handle_WhenSessionExpiredAtExactEndTime_ReturnsFailure()
    {
        var session = ActiveSession(NowUtc);
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);

        var result = await CreateHandler().Handle(ValidCommand(session.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.Expired");
    }

    [Fact]
    public async Task Handle_WhenAlertInvalid_ReturnsFailureWithoutSaving()
    {
        var session = ActiveSession(NowUtc.AddMinutes(30));
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);

        var result = await CreateHandler().Handle(ValidCommand(session.Id, deviceId: Guid.Empty), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_ReturnsFailureWithoutPublishing()
    {
        var session = ActiveSession(NowUtc.AddMinutes(30));
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await CreateHandler().Handle(ValidCommand(session.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("CreateTelemetryAlert.SaveFailed");
        await _publisher.DidNotReceive().Publish(Arg.Any<AlertCreatedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenValid_SavesReturnsIdAndPublishesNotification()
    {
        using var cts = new CancellationTokenSource();
        var session = ActiveSession(NowUtc.AddMinutes(30));
        _sessionRepo.GetAsync(session.Id, cts.Token).Returns(session);
        _unitOfWork.SaveChangesAsync(cts.Token).Returns(1);

        var result = await CreateHandler().Handle(ValidCommand(session.Id), cts.Token);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBe(Guid.Empty);
        await _alertRepo.Received(1).AddAsync(Arg.Is<TelemetryAlert>(a => a.Id == result.Value), cts.Token);
        await _publisher.Received(1).Publish(Arg.Is<AlertCreatedNotification>(n => n.AlertId == result.Value && n.ExamSessionId == session.Id), cts.Token);
    }
}
