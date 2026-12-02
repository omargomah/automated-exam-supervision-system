using Domain.Entities;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.GetAlertDetails
{
    public sealed class GetAlertDetailsQueryHandler
        : IRequestHandler<GetAlertDetailsQuery, Result<GetAlertDetailsResponse>>
    {
        private readonly ICameraAlertRepository _cameraAlertRepository;
        private readonly ITelemetryAlertRepository _telemetryAlertRepository;

        public GetAlertDetailsQueryHandler(ICameraAlertRepository cameraAlertRepository , ITelemetryAlertRepository telemetryAlertRepository)
        {
            _cameraAlertRepository = cameraAlertRepository;
            _telemetryAlertRepository = telemetryAlertRepository;
        }

        public async Task<Result<GetAlertDetailsResponse>> Handle(
            GetAlertDetailsQuery request,
            CancellationToken cancellationToken)
        {
            var cameraAlert = await _cameraAlertRepository.GetCameraAlertByIdAsync<CameraAlertDetailsDto>(
                request.AlertId,
                cancellationToken);

            if (cameraAlert is not null)
                return Result.Success(new GetAlertDetailsResponse(nameof(CameraAlert), cameraAlert));

            var telemetryAlert = await _telemetryAlertRepository.GetTelemetryAlertByIdAsync<TelemetryAlertDetailsDto>(
                request.AlertId,
                cancellationToken);

            return Result.Success(new GetAlertDetailsResponse(nameof(TelemetryAlert), telemetryAlert!));
        }
    }
}
