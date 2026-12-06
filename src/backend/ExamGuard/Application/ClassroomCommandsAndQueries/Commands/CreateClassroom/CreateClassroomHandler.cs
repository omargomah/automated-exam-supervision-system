using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Domain.Entities;
using Microsoft.Extensions.Logging;
namespace Application.ClassroomCommandsAndQueries.Commands.CreateClassroom
{
    public class CreateClassroomHandler : IRequestHandler<CreateClassroomCommand, Result<Guid>>
    {
        private readonly IClassroomRepository _classroomRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CreateClassroomHandler> _logger;

        public CreateClassroomHandler(IClassroomRepository classroomRepository, IUnitOfWork unitOfWork, ILogger<CreateClassroomHandler> logger)
        {
            _classroomRepository = classroomRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result<Guid>> Handle(CreateClassroomCommand command, CancellationToken cancellationToken)
        {

            // create a new classroom entity using the provided name and capacity
            var classroom = Classroom.Create(command.name, command.capacity);
            if (!classroom.IsSuccess)
                return Result.Failure<Guid>(classroom.Error!);

            // save the new classroom entity to the repository and commit the changes
            var newClassroom = classroom.Value!;
            await _classroomRepository.AddAsync(newClassroom, cancellationToken);
            if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
            { 
                 _logger.LogError("Failed to create classroom with name: {ClassroomName} and capacity: {ClassroomCapacity}", command.name, command.capacity);
                return Result.Failure<Guid>(Error.Create("Classroom.CreateFailed", "Failed to create classroom."));
            }

            return Result.Success(newClassroom.Id);
        }
    }
}
