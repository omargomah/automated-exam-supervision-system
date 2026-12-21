using Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert;
using Application.IServices;
using Application.Options;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;

namespace Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry
{
    public sealed class IngestTelemetryCommandHandler
        : IRequestHandler<IngestTelemetryCommand, Result<IngestTelemetryResponse>>
    {
        private readonly ITelemetryNodeRepository _telemetryNodeRepository;
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly ITelemetryAlertRepository _telemetryAlertRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApiKeyHasher _apiKeyHasher;
        private readonly ITelemetryAlertClassifier _classifier;
        private readonly TelemetryIngestOptions _options;
        private readonly ISender _sender;
        private readonly TimeProvider _timeProvider;

        public IngestTelemetryCommandHandler(
            ITelemetryNodeRepository telemetryNodeRepository,
            IExamSessionRepository examSessionRepository,
            ITelemetryAlertRepository telemetryAlertRepository,
            IUnitOfWork unitOfWork,
            IApiKeyHasher apiKeyHasher,
            ITelemetryAlertClassifier classifier,
             TelemetryIngestOptions options,
             ISender sender,
             TimeProvider timeProvider)
        {
            _telemetryNodeRepository = telemetryNodeRepository;
            _examSessionRepository = examSessionRepository;
            _telemetryAlertRepository = telemetryAlertRepository;
            _unitOfWork = unitOfWork;
            _apiKeyHasher = apiKeyHasher;
            _classifier = classifier;
            _options = options;
            _sender = sender;
            _timeProvider = timeProvider;
        }

        public async Task<Result<IngestTelemetryResponse>> Handle(
            IngestTelemetryCommand request,
            CancellationToken cancellationToken)
        {
            // 1. Authenticate: unknown device, malformed GUID, and wrong key all return the same error.
            if (!Guid.TryParse(request.DeviceId, out Guid nodeId))
            {
                return Result.Failure<IngestTelemetryResponse>(TelemetryErrors.InvalidCredentials);
            }

            var node = await _telemetryNodeRepository.GetAsync(nodeId, cancellationToken);
            if (node is null || !_apiKeyHasher.Verify(request.HashKey, node.ApiKeyHash))
            {
                return Result.Failure<IngestTelemetryResponse>(TelemetryErrors.InvalidCredentials);
            }

            // 2. Heartbeat (always saved separately so a later alert failure never loses it).
            node.RecordHeartbeat(request.RemoteIpAddress);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 3. Maintenance nodes accept heartbeats but do not generate alerts.
            if (node.Status == DeviceStatus.Maintenance)
            {
                return Result.Success(new IngestTelemetryResponse(Received: true, AlertCreated: false));
            }

            // 4. Resolve active exam session for the node's classroom and ensure it has not expired.
            var activeSession = await _examSessionRepository.GetActiveByClassroomIdAsync(
                node.ClassroomId,
                cancellationToken);

            DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            if (activeSession is null || activeSession.Status != ExamSessionStatus.Active || activeSession.EndTime <= utcNow)
            {
                return Result.Failure<IngestTelemetryResponse>(Error.Create(
                    "ExamSession.NotActive",
                    "No active, non-expired exam session exists for this telemetry node's classroom."));
            }

            // 5. Classify reading.
            var reading = new TelemetryReading(
                request.SoundLevel,
                request.SoundThreshold,
                request.SoundNoiseFloor,
                request.AcousticSpikeCount,
                request.RfLevel,
                request.BleDeviceCount,
                request.SuspiciousApCount,
                request.WifiRssi);

            var classification = _classifier.Classify(reading, _options);
            if (classification is null)
            {
                return Result.Success(new IngestTelemetryResponse(Received: true, AlertCreated: false));
            }

            // 6. Cooldown check per node + alert type.
            DateTime cooldownSinceUtc = DateTime.UtcNow.AddSeconds(-_options.CooldownSeconds);
            bool inCooldown = await _telemetryAlertRepository.HasRecentAlertAsync(
                node.Id,
                classification.AlertType,
                cooldownSinceUtc,
                cancellationToken);

            if (inCooldown)
            {
                return Result.Success(new IngestTelemetryResponse(Received: true, AlertCreated: false));
            }

            // 7. Create alert and trigger real-time notification via existing command.
            decimal rfLevel = Math.Round((decimal)request.RfLevel, Constants.TelemetryAlert.RfLevelScale, MidpointRounding.AwayFromZero);
            decimal soundLevel = Math.Round((decimal)request.SoundLevel, Constants.TelemetryAlert.SoundLevelScale, MidpointRounding.AwayFromZero);

            var createResult = await _sender.Send(
                new CreateTelemetryAlertCommand(
                    DeviceId: node.Id,
                    ExamSessionId: activeSession.Id,
                    TelemetryAlertType: classification.AlertType,
                    ConfidenceScore: classification.ConfidenceScore,
                    RfLevel: rfLevel,
                    SoundLevel: soundLevel,
                    IsSpike: true,
                    BleDeviceCount: request.BleDeviceCount,
                    SuspiciousApCount: request.SuspiciousApCount),
                cancellationToken);

            if (createResult.IsFail)
            {
                return Result.Failure<IngestTelemetryResponse>(createResult.Error!);
            }

            return Result.Success(new IngestTelemetryResponse(Received: true, AlertCreated: true));
        }
    }
}
