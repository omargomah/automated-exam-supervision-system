using Application.AlertCommandsAndQueries.Commands.ReviewAlert;
using Application.IServices;
using Application.Notifications.AlertStatusChanged;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.AlertCommandsAndQueries.Commands.ReviewAlert;

public class ReviewAlertCommandHandlerTests
{
    private readonly IAlertEventRepository _alertRepo = Substitute.For<IAlertEventRepository>();
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPublisher _publisher = Substitute.For<IPublisher>();
    private readonly IEmailService _emailService = Substitute.For<IEmailService>();

    private ReviewAlertCommandHandler CreateHandler() => new(
        _alertRepo, _sessionRepo, _unitOfWork, _publisher, _emailService,
        NullLogger<ReviewAlertCommandHandler>.Instance);

    private static (TelemetryAlert Alert, ExamSession Session) CreateAlertAndSession(string email = "staff@examguard.local")
    {
        var session = ExamSession.Create("Math", DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1), Guid.NewGuid(), Guid.NewGuid(), email).Value!;
        var alert = TelemetryAlert.Create(Guid.NewGuid(), session.Id, TelemetryAlertType.RfSpike, 80m, 1m, 0.2m, true).Value!;
        return (alert, session);
    }

    [Fact]
    public async Task Handle_WhenReviewInvalid_ReturnsFailureWithoutSaving()
    {
        var (alert, _) = CreateAlertAndSession();
        _alertRepo.GetAsync(alert.Id, Arg.Any<CancellationToken>()).Returns(alert);

        var result = await CreateHandler().Handle(new ReviewAlertCommand(alert.Id, Guid.NewGuid(), AlertStatus.Pending, null), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("AlertEvent.InvalidReviewStatus");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenConcurrencyConflict_ReturnsAlreadyReviewedWithoutPublishing()
    {
        var (alert, _) = CreateAlertAndSession();
        _alertRepo.GetAsync(alert.Id, Arg.Any<CancellationToken>()).Returns(alert);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ConcurrencyConflictException("conflict"));

        var result = await CreateHandler().Handle(new ReviewAlertCommand(alert.Id, Guid.NewGuid(), AlertStatus.Confirmed, "ok"), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ReviewAlert.AlreadyReviewed");
        await _publisher.DidNotReceive().Publish(Arg.Any<AlertStatusChangedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveReturnsZero_ReturnsFailureWithoutPublishing()
    {
        var (alert, _) = CreateAlertAndSession();
        _alertRepo.GetAsync(alert.Id, Arg.Any<CancellationToken>()).Returns(alert);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await CreateHandler().Handle(new ReviewAlertCommand(alert.Id, Guid.NewGuid(), AlertStatus.Confirmed, "ok"), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ReviewAlert.SaveFailed");
        await _publisher.DidNotReceive().Publish(Arg.Any<AlertStatusChangedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenRejected_PublishesNotificationAndDoesNotSendEmail()
    {
        var (alert, _) = CreateAlertAndSession();
        _alertRepo.GetAsync(alert.Id, Arg.Any<CancellationToken>()).Returns(alert);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var result = await CreateHandler().Handle(new ReviewAlertCommand(alert.Id, Guid.NewGuid(), AlertStatus.Rejected, "false positive"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _publisher.Received(1).Publish(Arg.Is<AlertStatusChangedNotification>(n => n.AlertId == alert.Id && n.NewStatus == AlertStatus.Rejected), Arg.Any<CancellationToken>());
        await _emailService.DidNotReceiveWithAnyArgs().SendAlertReviewEmailAsync(default!, default, default!, default!, default, default, default, default);
    }

    [Fact]
    public async Task Handle_WhenConfirmed_PublishesAndSendsEmail()
    {
        using var cts = new CancellationTokenSource();
        var (alert, session) = CreateAlertAndSession();
        _alertRepo.GetAsync(alert.Id, cts.Token).Returns(alert);
        _sessionRepo.GetWithDetailsAsync(session.Id, cts.Token).Returns(session);
        _unitOfWork.SaveChangesAsync(cts.Token).Returns(1);

        var result = await CreateHandler().Handle(new ReviewAlertCommand(alert.Id, Guid.NewGuid(), AlertStatus.Confirmed, "confirmed"), cts.Token);

        result.IsSuccess.Should().BeTrue();
        await _emailService.Received(1).SendAlertReviewEmailAsync(
            "staff@examguard.local",
            alert.Id,
            session.Title,
            string.Empty,
            AlertStatus.Confirmed,
            "confirmed",
            Arg.Any<DateTime>(),
            cts.Token);
    }

    [Fact]
    public async Task Handle_WhenConfirmedAndEmailThrows_StillReturnsSuccess()
    {
        var (alert, session) = CreateAlertAndSession();
        _alertRepo.GetAsync(alert.Id, Arg.Any<CancellationToken>()).Returns(alert);
        _sessionRepo.GetWithDetailsAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        _emailService.SendAlertReviewEmailAsync(default!, default, default!, default!, default, default, default, default)
            .ThrowsAsyncForAnyArgs(new InvalidOperationException("SMTP down"));

        var result = await CreateHandler().Handle(new ReviewAlertCommand(alert.Id, Guid.NewGuid(), AlertStatus.Confirmed, "confirmed"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }
}
