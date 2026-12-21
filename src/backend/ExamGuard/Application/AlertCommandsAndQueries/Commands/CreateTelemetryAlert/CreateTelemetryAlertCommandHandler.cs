using Application.Notifications.AlertCreated;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;

namespace Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert
{
    public sealed class CreateTelemetryAlertCommandHandler : IRequestHandler<CreateTelemetryAlertCommand, Result<Guid>>
    {
        private readonly ITelemetryAlertRepository _telemetryAlertRepository;
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;
        private readonly TimeProvider _timeProvider;

        public CreateTelemetryAlertCommandHandler(
            ITelemetryAlertRepository telemetryAlertRepository,
            IExamSessionRepository examSessionRepository,
            IUnitOfWork unitOfWork,
            IPublisher publisher,
            TimeProvider timeProvider)
        {
            _telemetryAlertRepository = telemetryAlertRepository;
            _examSessionRepository = examSessionRepository;
            _unitOfWork = unitOfWork;
            _publisher = publisher;
            _timeProvider = timeProvider;
        }

        public async Task<Result<Guid>> Handle(CreateTelemetryAlertCommand request, CancellationToken cancellationToken)
        {
            var examSession = await _examSessionRepository.GetAsync(request.ExamSessionId, cancellationToken);
            if (examSession is null)
                return Result.Failure<Guid>(Error.Create("ExamSession.NotFound", "Exam session was not found."));

            if (examSession.Status != ExamSessionStatus.Active)
                return Result.Failure<Guid>(Error.Create("ExamSession.NotActive", "Cannot create an alert for an exam session that is not active."));

            if (examSession.EndTime <= _timeProvider.GetUtcNow().UtcDateTime)
                return Result.Failure<Guid>(Error.Create("ExamSession.Expired", "Cannot create an alert for an exam session whose end time has passed."));

            var alertResult = TelemetryAlert.Create(
                request.DeviceId,
                request.ExamSessionId,
                request.TelemetryAlertType,
                request.ConfidenceScore,
                request.RfLevel,
                request.SoundLevel,
                request.IsSpike,
                request.BleDeviceCount,
                request.SuspiciousApCount);

            if (alertResult.IsFail)
                return Result.Failure<Guid>(alertResult.Error!);

            var alert = alertResult.Value!;
            await _telemetryAlertRepository.AddAsync(alert, cancellationToken);

            if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
                return Result.Failure<Guid>(Error.Create("CreateTelemetryAlert.SaveFailed", "Failed to save telemetry alert."));

            // Publish only after SaveChangesAsync succeeds
            await _publisher.Publish(
                new AlertCreatedNotification(alert.Id, alert.ExamSessionId),
                cancellationToken);

            return Result.Success(alert.Id);
        }
    }
}
