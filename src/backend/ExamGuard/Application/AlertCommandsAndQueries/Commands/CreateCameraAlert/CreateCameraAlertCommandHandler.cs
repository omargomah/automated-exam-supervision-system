using Application.IServices;
using Application.Notifications.AlertCreated;
using Domain.Entities;
using Domain.Enums;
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
        private readonly IExamSessionRepository _examSessionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<CreateCameraAlertCommandHandler> _logger;

        public CreateCameraAlertCommandHandler(
            ICloudinaryService cloudinaryService,
            ICameraAlertRepository cameraAlertRepository,
            IExamSessionRepository examSessionRepository,
            IUnitOfWork unitOfWork,
            IPublisher publisher,
            TimeProvider timeProvider,
            ILogger<CreateCameraAlertCommandHandler> logger)
        {
            _cloudinaryService = cloudinaryService;
            _cameraAlertRepository = cameraAlertRepository;
            _examSessionRepository = examSessionRepository;
            _unitOfWork = unitOfWork;
            _publisher = publisher;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<Result> Handle(CreateCameraAlertCommand request, CancellationToken cancellationToken)
        {
            var examSession = await _examSessionRepository.GetAsync(request.ExamSessionId, cancellationToken);
            if (examSession is null)
                return Result.Failure(Error.Create("ExamSession.NotFound", "Exam session was not found."));

            if (examSession.Status != ExamSessionStatus.Active)
                return Result.Failure(Error.Create("ExamSession.NotActive", "Cannot create an alert for an exam session that is not active."));

            if (examSession.EndTime <= _timeProvider.GetUtcNow().UtcDateTime)
                return Result.Failure(Error.Create("ExamSession.Expired", "Cannot create an alert for an exam session whose end time has passed."));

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
