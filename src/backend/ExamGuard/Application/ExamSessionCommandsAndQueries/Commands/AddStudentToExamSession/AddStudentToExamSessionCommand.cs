using Domain.Shared;
using MediatR;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddStudentToExamSession
{
    public sealed record AddStudentToExamSessionCommand(
        Guid ExamSessionId,
        Guid StudentId,
        Guid SeatId) : IRequest<Result<Guid>>;
}
