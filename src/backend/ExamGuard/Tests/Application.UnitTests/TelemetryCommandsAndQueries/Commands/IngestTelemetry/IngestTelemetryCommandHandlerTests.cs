using Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert;
using Application.IServices;
using Application.Options;
using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Application.UnitTests.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using FluentAssertions;
using MediatR;
using NSubstitute;

namespace Application.UnitTests.TelemetryCommandsAndQueries.Commands.IngestTelemetry;

public class IngestTelemetryCommandHandlerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    private static TelemetryNode CreateNode(Guid classroomId, DeviceStatus status = DeviceStatus.Online) =>
        TelemetryNode.Create(classroomId, "AA:BB:CC:DD:00:01", new string('a', 64), "192.168.1.10", status).Value!;

    private static IngestTelemetryCommand CreateCommand(string deviceId, string key = "secret") =>
        new(deviceId, key, 0.1, 0.05, 0.01, 1, 0.0, 0, 0, -70, "192.168.1.10");

    [Fact]
    public async Task IngestTelemetry_WhenSessionIsCompletedOrExpired_ReturnsFailure()
    {
        Guid classroomId = Guid.NewGuid();
        var node = CreateNode(classroomId);
        var expiredActiveSession = ExamSession.Create(
            "Expired Active", NowUtc.AddHours(-2), NowUtc.AddMinutes(-1),
            Guid.NewGuid(), classroomId, "staff@examguard.local").Value!;
        expiredActiveSession.Start();

        var nodeRepo = Substitute.For<ITelemetryNodeRepository>();
        nodeRepo.GetAsync(node.Id, Arg.Any<CancellationToken>()).Returns(node);
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        sessionRepo.GetActiveByClassroomIdAsync(classroomId, Arg.Any<CancellationToken>()).Returns(expiredActiveSession);
        var hasher = Substitute.For<IApiKeyHasher>();
        hasher.Verify("secret", node.ApiKeyHash).Returns(true);

        var handler = new IngestTelemetryCommandHandler(
            nodeRepo, sessionRepo, Substitute.For<ITelemetryAlertRepository>(),
            Substitute.For<IUnitOfWork>(), hasher, Substitute.For<ITelemetryAlertClassifier>(),
            new TelemetryIngestOptions(), Substitute.For<ISender>(), new FixedTimeProvider(NowUtc));

        var result = await handler.Handle(CreateCommand(node.Id.ToString()), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be("ExamSession.NotActive");
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("")]
    public async Task Handle_WhenDeviceIdMalformed_ReturnsInvalidCredentials(string deviceId)
    {
        var handler = new IngestTelemetryCommandHandler(
            Substitute.For<ITelemetryNodeRepository>(), Substitute.For<IExamSessionRepository>(),
            Substitute.For<ITelemetryAlertRepository>(), Substitute.For<IUnitOfWork>(),
            Substitute.For<IApiKeyHasher>(), Substitute.For<ITelemetryAlertClassifier>(),
            new TelemetryIngestOptions(), Substitute.For<ISender>(), new FixedTimeProvider(NowUtc));

        var result = await handler.Handle(CreateCommand(deviceId), CancellationToken.None);

        result.IsFail.Should().BeTrue();
        result.Error!.Code.Should().Be(TelemetryErrors.InvalidCredentials.Code);
    }

    [Fact]
    public async Task Handle_WhenNodeUnknownOrWrongKey_ReturnsInvalidCredentials()
    {
        var node = CreateNode(Guid.NewGuid());
        var nodeRepo = Substitute.For<ITelemetryNodeRepository>();
        nodeRepo.GetAsync(node.Id, Arg.Any<CancellationToken>()).Returns(node);
        var hasher = Substitute.For<IApiKeyHasher>();
        hasher.Verify("wrong", node.ApiKeyHash).Returns(false);

        var handler = new IngestTelemetryCommandHandler(
            nodeRepo, Substitute.For<IExamSessionRepository>(), Substitute.For<ITelemetryAlertRepository>(),
            Substitute.For<IUnitOfWork>(), hasher, Substitute.For<ITelemetryAlertClassifier>(),
            new TelemetryIngestOptions(), Substitute.For<ISender>(), new FixedTimeProvider(NowUtc));

        var wrongKey = await handler.Handle(CreateCommand(node.Id.ToString(), "wrong"), CancellationToken.None);
        wrongKey.Error!.Code.Should().Be(TelemetryErrors.InvalidCredentials.Code);

        var missing = await handler.Handle(CreateCommand(Guid.NewGuid().ToString()), CancellationToken.None);
        missing.Error!.Code.Should().Be(TelemetryErrors.InvalidCredentials.Code);
    }

    [Fact]
    public async Task Handle_WhenNodeInMaintenance_SavesHeartbeatAndReturnsNoAlert()
    {
        var node = CreateNode(Guid.NewGuid(), DeviceStatus.Maintenance);
        var nodeRepo = Substitute.For<ITelemetryNodeRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var hasher = Substitute.For<IApiKeyHasher>();
        nodeRepo.GetAsync(node.Id, Arg.Any<CancellationToken>()).Returns(node);
        hasher.Verify("secret", node.ApiKeyHash).Returns(true);

        var handler = new IngestTelemetryCommandHandler(
            nodeRepo, sessionRepo, Substitute.For<ITelemetryAlertRepository>(),
            uow, hasher, Substitute.For<ITelemetryAlertClassifier>(),
            new TelemetryIngestOptions(), Substitute.For<ISender>(), new FixedTimeProvider(NowUtc));

        var result = await handler.Handle(CreateCommand(node.Id.ToString()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new IngestTelemetryResponse(true, false));
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await sessionRepo.DidNotReceive().GetActiveByClassroomIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenClassifierReturnsNull_ReturnsNoAlert()
    {
        var classroomId = Guid.NewGuid();
        var node = CreateNode(classroomId);
        var session = ExamSession.Create("Math", NowUtc.AddHours(-1), NowUtc.AddHours(1), Guid.NewGuid(), classroomId, "s@examguard.local").Value!;
        session.Start();

        var nodeRepo = Substitute.For<ITelemetryNodeRepository>();
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var hasher = Substitute.For<IApiKeyHasher>();
        var classifier = Substitute.For<ITelemetryAlertClassifier>();
        nodeRepo.GetAsync(node.Id, Arg.Any<CancellationToken>()).Returns(node);
        sessionRepo.GetActiveByClassroomIdAsync(classroomId, Arg.Any<CancellationToken>()).Returns(session);
        hasher.Verify("secret", node.ApiKeyHash).Returns(true);
        classifier.Classify(Arg.Any<TelemetryReading>(), Arg.Any<TelemetryIngestOptions>()).Returns((TelemetryClassificationResult?)null);

        var handler = new IngestTelemetryCommandHandler(
            nodeRepo, sessionRepo, Substitute.For<ITelemetryAlertRepository>(),
            Substitute.For<IUnitOfWork>(), hasher, classifier,
            new TelemetryIngestOptions(), Substitute.For<ISender>(), new FixedTimeProvider(NowUtc));

        var result = await handler.Handle(CreateCommand(node.Id.ToString()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new IngestTelemetryResponse(true, false));
    }

    [Fact]
    public async Task Handle_WhenAlertCreatedSuccessfully_ReturnsAlertCreatedTrue()
    {
        var classroomId = Guid.NewGuid();
        var node = CreateNode(classroomId);
        var session = ExamSession.Create("Math", NowUtc.AddHours(-1), NowUtc.AddHours(1), Guid.NewGuid(), classroomId, "s@examguard.local").Value!;
        session.Start();

        var nodeRepo = Substitute.For<ITelemetryNodeRepository>();
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var alertRepo = Substitute.For<ITelemetryAlertRepository>();
        var hasher = Substitute.For<IApiKeyHasher>();
        var classifier = Substitute.For<ITelemetryAlertClassifier>();
        var sender = Substitute.For<ISender>();
        nodeRepo.GetAsync(node.Id, Arg.Any<CancellationToken>()).Returns(node);
        sessionRepo.GetActiveByClassroomIdAsync(classroomId, Arg.Any<CancellationToken>()).Returns(session);
        hasher.Verify("secret", node.ApiKeyHash).Returns(true);
        classifier.Classify(Arg.Any<TelemetryReading>(), Arg.Any<TelemetryIngestOptions>())
            .Returns(new TelemetryClassificationResult(TelemetryAlertType.AcousticAnomaly, 80m, [TelemetryAlertType.AcousticAnomaly]));
        alertRepo.HasRecentAlertAsync(node.Id, TelemetryAlertType.AcousticAnomaly, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(false);
        sender.Send(Arg.Any<CreateTelemetryAlertCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(Guid.NewGuid()));

        var handler = new IngestTelemetryCommandHandler(
            nodeRepo, sessionRepo, alertRepo, Substitute.For<IUnitOfWork>(),
            hasher, classifier, new TelemetryIngestOptions(), sender, new FixedTimeProvider(NowUtc));

        var result = await handler.Handle(CreateCommand(node.Id.ToString()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new IngestTelemetryResponse(true, true));
    }

    [Fact]
    public async Task Handle_CooldownCheck_UsesInjectedTimeProvider()
    {
        var classroomId = Guid.NewGuid();
        var node = CreateNode(classroomId);
        var session = ExamSession.Create("Math", NowUtc.AddHours(-1), NowUtc.AddHours(1), Guid.NewGuid(), classroomId, "s@examguard.local").Value!;
        session.Start();
        var options = new TelemetryIngestOptions { CooldownSeconds = 30 };

        var nodeRepo = Substitute.For<ITelemetryNodeRepository>();
        var sessionRepo = Substitute.For<IExamSessionRepository>();
        var alertRepo = Substitute.For<ITelemetryAlertRepository>();
        var hasher = Substitute.For<IApiKeyHasher>();
        var classifier = Substitute.For<ITelemetryAlertClassifier>();
        nodeRepo.GetAsync(node.Id, Arg.Any<CancellationToken>()).Returns(node);
        sessionRepo.GetActiveByClassroomIdAsync(classroomId, Arg.Any<CancellationToken>()).Returns(session);
        hasher.Verify("secret", node.ApiKeyHash).Returns(true);
        classifier.Classify(Arg.Any<TelemetryReading>(), Arg.Any<TelemetryIngestOptions>())
            .Returns(new TelemetryClassificationResult(TelemetryAlertType.AcousticAnomaly, 80m, [TelemetryAlertType.AcousticAnomaly]));
        alertRepo.HasRecentAlertAsync(node.Id, TelemetryAlertType.AcousticAnomaly, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);

        var handler = new IngestTelemetryCommandHandler(
            nodeRepo, sessionRepo, alertRepo, Substitute.For<IUnitOfWork>(),
            hasher, classifier, options, Substitute.For<ISender>(), new FixedTimeProvider(NowUtc));

        await handler.Handle(CreateCommand(node.Id.ToString()), CancellationToken.None);

        await alertRepo.Received(1).HasRecentAlertAsync(
            node.Id,
            TelemetryAlertType.AcousticAnomaly,
            NowUtc.AddSeconds(-30),
            Arg.Any<CancellationToken>());
    }
}
