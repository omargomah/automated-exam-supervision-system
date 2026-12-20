using Application.Notifications.AlertCreated;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;

namespace Application.AlertCommandsAndQueries.Commands.CreateTelemetryAlert
{
    public sealed class CreateTelemetryAlertCommandHandler : IRequestHandler<CreateTelemetryAlertCommand, Result<Guid>>
    {
        private readonly ITelemetryAlertRepository _telemetryAlertRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;

        public CreateTelemetryAlertCommandHandler(
            ITelemetryAlertRepository telemetryAlertRepository,
            IUnitOfWork unitOfWork,
            IPublisher publisher)
        {
            _telemetryAlertRepository = telemetryAlertRepository;
            _unitOfWork = unitOfWork;
            _publisher = publisher;
        }

        public async Task<Result<Guid>> Handle(CreateTelemetryAlertCommand request, CancellationToken cancellationToken)
        {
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
