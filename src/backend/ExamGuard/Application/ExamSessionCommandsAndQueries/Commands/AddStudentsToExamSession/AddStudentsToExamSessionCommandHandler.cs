using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddStudentsToExamSession
{
    public class AddStudentsToExamSessionCommandHandler
        : IRequestHandler<AddStudentsToExamSessionCommand, Result<List<Guid>>>
    {
        private readonly IExamSeatAssignmentRepository _examSeatAssignmentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AddStudentsToExamSessionCommandHandler> _logger;

        public AddStudentsToExamSessionCommandHandler(
            IExamSeatAssignmentRepository examSeatAssignmentRepository,
            IUnitOfWork unitOfWork,
            ILogger<AddStudentsToExamSessionCommandHandler> logger)
        {
            _examSeatAssignmentRepository = examSeatAssignmentRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result<List<Guid>>> Handle(
            AddStudentsToExamSessionCommand request,
            CancellationToken cancellationToken)
        {
            var createdAssignmentIds = new List<Guid>(request.Students.Count);

            foreach (var student in request.Students)
            {
                var assignmentResult = ExamSeatAssignment.Create(
                    request.ExamSessionId,
                    student.StudentId,
                    student.SeatId);

                if (assignmentResult.IsFail)
                {
                    return Result.Failure<List<Guid>>(assignmentResult.Error!);
                }

                var assignment = assignmentResult.Value!;
                await _examSeatAssignmentRepository.AddAsync(assignment, cancellationToken);
                createdAssignmentIds.Add(assignment.Id);
            }

            if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
            {
                _logger.LogWarning(
                    "Failed to save student assignments for exam session {ExamSessionId}.",
                    request.ExamSessionId);
                return Result.Failure<List<Guid>>(
                    Error.Create("Database.SaveFailed", "No changes were saved to the database."));
            }

            return Result.Success(createdAssignmentIds);
        }
    }
}
