using Application.IServices;
using Application.Notifications.AlertCreated;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.AlertCommandsAndQueries.Commands.CreateCameraAlert
{
    public sealed class CreateCameraAlertCommandHandler : IRequestHandler<CreateCameraAlertCommand, Result>
    {
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ICameraAlertRepository _cameraAlertRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;
        private readonly ILogger<CreateCameraAlertCommandHandler> _logger;

        public CreateCameraAlertCommandHandler(
            ICloudinaryService cloudinaryService,
            ICameraAlertRepository cameraAlertRepository,
            IUnitOfWork unitOfWork,
            IPublisher publisher,
            ILogger<CreateCameraAlertCommandHandler> logger)
        {
            _cloudinaryService = cloudinaryService;
            _cameraAlertRepository = cameraAlertRepository;
            _unitOfWork = unitOfWork;
            _publisher = publisher;
            _logger = logger;
        }

        public async Task<Result> Handle(CreateCameraAlertCommand request, CancellationToken cancellationToken)
        {
            // Upload the video to Cloudinary first
            var uploadResult = await _cloudinaryService.UploadVideoAsync(request.Video, cancellationToken);
            if (uploadResult.IsFail)
                return Result.Failure(uploadResult.Error!);

            var uploadedMedia = uploadResult.Value!;

            // Create the CameraAlert entity
            var alertResult = CameraAlert.Create(
                request.DeviceId,
                request.StudentId,
                request.ExamSessionId,
                request.VideoAlertType,
                request.ConfidenceScore,
                uploadedMedia);

            if (alertResult.IsFail)
            {
                await _cloudinaryService.DeleteVideoAsync(uploadedMedia.PublicId, cancellationToken);
                return Result.Failure(alertResult.Error!);
            }

            var alert = alertResult.Value!;
            await _cameraAlertRepository.AddAsync(alert, cancellationToken);

            try
            {
                if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
                {
                    _logger.LogError("Failed to save camera alert to database.");
                    await _cloudinaryService.DeleteVideoAsync(uploadedMedia.PublicId, cancellationToken);
                    return Result.Failure<Guid>(Error.Create("CreateCameraAlert.SaveFailed", "Failed to save camera alert."));
                }
            }
            catch (Exception ex)
            {
                await _cloudinaryService.DeleteVideoAsync(uploadedMedia.PublicId, cancellationToken);
                _logger.LogCritical(ex, "An unexpected error occurred while saving the camera alert to the database.");
                return Result.Failure<Guid>(Error.Create("CreateCameraAlert.SaveFailed", "An unexpected error occurred while saving the camera alert."));
            }

            // Publish only after SaveChangesAsync succeeds
            await _publisher.Publish(
                new AlertCreatedNotification(alert.Id, alert.ExamSessionId),
                cancellationToken);

            return Result.Success();
        }
    }
}
