using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession
{
    public class AddStudentToExamSessionCommandHandler : IRequestHandler<AddStudentToExamSessionCommand, Result<Guid>>
    {
        private readonly IExamSeatAssignmentRepository _examSeatAssignmentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AddStudentToExamSessionCommandHandler> _logger;

        public AddStudentToExamSessionCommandHandler(
            IExamSeatAssignmentRepository examSeatAssignmentRepository,
            IUnitOfWork unitOfWork,
            ILogger<AddStudentToExamSessionCommandHandler> logger)
        {
            _examSeatAssignmentRepository = examSeatAssignmentRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result<Guid>> Handle(AddStudentToExamSessionCommand command, CancellationToken cancellationToken)
        {
            var assignmentResult = ExamSeatAssignment.Create(
                command.ExamSessionId,
                command.StudentId,
                command.SeatId);

            if (assignmentResult.IsFail)
            {
                return Result.Failure<Guid>(assignmentResult.Error!);
            }

            var assignment = assignmentResult.Value!;
            await _examSeatAssignmentRepository.AddAsync(assignment, cancellationToken);

            if (await _unitOfWork.SaveChangesAsync(cancellationToken) == 0)
            {
                _logger.LogWarning(
                    "Failed to save student {StudentId} registration for exam session {ExamSessionId}.",
                    command.StudentId,
                    command.ExamSessionId);
                return Result.Failure<Guid>(Error.Create("Database.SaveFailed", "No changes were saved to the database."));
            }

            return Result.Success(assignment.Id);
        }
    }
}
