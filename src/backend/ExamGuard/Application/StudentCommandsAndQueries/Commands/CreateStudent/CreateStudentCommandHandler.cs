using Application.IServices;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.StudentCommandsAndQueries.Commands.CreateStudent
{
    public class CreateStudentCommandHandler : IRequestHandler<CreateStudentCommand, Result>
    {
        private readonly ICloudinaryService _cloudinaryService;
        private readonly IStudentRepository _studentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CreateStudentCommandHandler> _logger;

        public CreateStudentCommandHandler(
            ICloudinaryService cloudinaryService,
            IStudentRepository studentRepository,
            IUnitOfWork unitOfWork,
            ILogger<CreateStudentCommandHandler> logger)
        {
            _cloudinaryService = cloudinaryService;
            _studentRepository = studentRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result> Handle(CreateStudentCommand request, CancellationToken cancellationToken)
        {
            // Upload the image to Cloudinary 
            var uploadResult = await _cloudinaryService.UploadImageAsync(request.Image, cancellationToken);
            if (uploadResult.IsFail)
                return Result.Failure(uploadResult.Error!);            
            var uploadedMedia = uploadResult.Value!;

            // Create a new student entity with the provided details and the uploaded media
            var studentResult = Student.Create(
                request.FName,
                request.LName,
                request.StudentCode,
                uploadedMedia);

            if (studentResult.IsFail)
            {
                await _cloudinaryService.DeleteImageAsync(uploadedMedia.PublicId, cancellationToken);
                return Result.Failure(studentResult.Error!);
            }

            await _studentRepository.AddAsync(studentResult.Value!, cancellationToken);

            // Save changes to the database and handle potential failures
            try
            {
                if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
                {
                    _logger.LogError("Failed to save student to database.");
                    await _cloudinaryService.DeleteImageAsync(uploadedMedia.PublicId, cancellationToken);
                    return Result.Failure(Error.Create("Student.SaveFailed", "Failed to save student."));
                }
            }
            catch
            {
                await _cloudinaryService.DeleteImageAsync(uploadedMedia.PublicId, cancellationToken);
                _logger.LogCritical("An unexpected error occurred while saving the student to the database.");
                return Result.Failure(Error.Create("Student.SaveFailed", "An unexpected error occurred while saving the student."));
            }
            return Result.Success();
        }

    }
}
