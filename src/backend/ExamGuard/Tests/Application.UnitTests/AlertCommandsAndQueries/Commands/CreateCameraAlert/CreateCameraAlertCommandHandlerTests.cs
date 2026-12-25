using Application.AlertCommandsAndQueries.Commands.CreateCameraAlert;
using Application.IServices;
using Application.Notifications.AlertCreated;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using Domain.ValueObjects;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.AlertCommandsAndQueries.Commands.CreateCameraAlert;

public class CreateCameraAlertCommandHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

    private readonly ICloudinaryService _cloudinary = Substitute.For<ICloudinaryService>();
    private readonly ICameraAlertRepository _alertRepo = Substitute.For<ICameraAlertRepository>();
    private readonly IExamSessionRepository _sessionRepo = Substitute.For<IExamSessionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPublisher _publisher = Substitute.For<IPublisher>();

    private CreateCameraAlertCommandHandler CreateHandler() => new(
        _cloudinary, _alertRepo, _sessionRepo, _unitOfWork, _publisher,
        new FixedTimeProvider(NowUtc),
        NullLogger<CreateCameraAlertCommandHandler>.Instance);

    private static CreateCameraAlertCommand ValidCommand(Guid? sessionId = null, Guid? deviceId = null, Guid? studentId = null) =>
        new(
            deviceId ?? Guid.NewGuid(),
            studentId ?? Guid.NewGuid(),
            sessionId ?? Guid.NewGuid(),
            VideoAlertType.LookingAway,
            85m,
            Substitute.For<IFormFile>());

    private static ExamSession ActiveSession(DateTime endUtc)
    {
        var session = ExamSession.Create("Math", NowUtc.AddHours(-1), endUtc, Guid.NewGuid(), Guid.NewGuid(), "s@examguard.local").Value!;
        session.Start();
        return session;
    }

    [Fact]
    public async Task Handle_WhenSessionNotFound_ReturnsNotFoundWithoutUpload()
    {
        _sessionRepo.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((ExamSession?)null);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.NotFound");
        await _cloudinary.DidNotReceive().UploadVideoAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSessionNotActive_ReturnsNotActiveWithoutUpload()
    {
        var scheduled = ExamSession.Create("Math", NowUtc, NowUtc.AddHours(1), Guid.NewGuid(), Guid.NewGuid(), "s@examguard.local").Value!;
        _sessionRepo.GetAsync(scheduled.Id, Arg.Any<CancellationToken>()).Returns(scheduled);

        var result = await CreateHandler().Handle(ValidCommand(scheduled.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.NotActive");
        await _cloudinary.DidNotReceive().UploadVideoAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSessionExpiredAtExactEndTime_ReturnsExpiredWithoutUpload()
    {
        var session = ActiveSession(NowUtc);
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);

        var result = await CreateHandler().Handle(ValidCommand(session.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.Expired");
        await _cloudinary.DidNotReceive().UploadVideoAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenUploadFails_ReturnsUploadErrorWithoutSaving()
    {
        var session = ActiveSession(NowUtc.AddMinutes(30));
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _cloudinary.UploadVideoAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<MediaFile>(Error.Create("Upload.Fail", "failed")));

        var result = await CreateHandler().Handle(ValidCommand(session.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("Upload.Fail");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenAlertCreationFails_DeletesUploadedVideo()
    {
        var session = ActiveSession(NowUtc.AddMinutes(30));
        var media = MediaFile.Create("https://cdn/v.mp4", "videos/abc").Value!;
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _cloudinary.UploadVideoAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>()).Returns(Result.Success(media));

        var result = await CreateHandler().Handle(ValidCommand(session.Id, deviceId: Guid.Empty), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        await _cloudinary.Received(1).DeleteVideoAsync("videos/abc", Arg.Any<CancellationToken>());
        await _publisher.DidNotReceive().Publish(Arg.Any<AlertCreatedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveChangesReturnsZero_DeletesVideoAndDoesNotPublish()
    {
        var session = ActiveSession(NowUtc.AddMinutes(30));
        var media = MediaFile.Create("https://cdn/v.mp4", "videos/abc").Value!;
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _cloudinary.UploadVideoAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>()).Returns(Result.Success(media));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(0);

        var result = await CreateHandler().Handle(ValidCommand(session.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("CreateCameraAlert.SaveFailed");
        await _cloudinary.Received(1).DeleteVideoAsync("videos/abc", Arg.Any<CancellationToken>());
        await _publisher.DidNotReceive().Publish(Arg.Any<AlertCreatedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveChangesThrows_DeletesVideoAndReturnsFailure()
    {
        var session = ActiveSession(NowUtc.AddMinutes(30));
        var media = MediaFile.Create("https://cdn/v.mp4", "videos/abc").Value!;
        _sessionRepo.GetAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _cloudinary.UploadVideoAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>()).Returns(Result.Success(media));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("DB down"));

        var result = await CreateHandler().Handle(ValidCommand(session.Id), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("CreateCameraAlert.SaveFailed");
        await _cloudinary.Received(1).DeleteVideoAsync("videos/abc", Arg.Any<CancellationToken>());
        await _publisher.DidNotReceive().Publish(Arg.Any<AlertCreatedNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenValid_SavesAlertAndPublishesNotificationWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var session = ActiveSession(NowUtc.AddMinutes(30));
        var media = MediaFile.Create("https://cdn/v.mp4", "videos/abc").Value!;
        _sessionRepo.GetAsync(session.Id, cts.Token).Returns(session);
        _cloudinary.UploadVideoAsync(Arg.Any<IFormFile>(), cts.Token).Returns(Result.Success(media));
        _unitOfWork.SaveChangesAsync(cts.Token).Returns(1);

        var result = await CreateHandler().Handle(ValidCommand(session.Id), cts.Token);

        result.IsSuccess.Should().BeTrue();
        await _alertRepo.Received(1).AddAsync(Arg.Is<CameraAlert>(a => a.ExamSessionId == session.Id), cts.Token);
        await _publisher.Received(1).Publish(Arg.Is<AlertCreatedNotification>(n => n.ExamSessionId == session.Id), cts.Token);
    }
}
