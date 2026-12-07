using Domain.Shared;
using MediatR;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddStudentsToExamSession
{
    public sealed record ExamSessionStudentDto(Guid StudentId, Guid? SeatId = null);

    public sealed record AddStudentsToExamSessionCommand(
        Guid ExamSessionId,
        List<ExamSessionStudentDto> Students) : IRequest<Result<List<Guid>>>;
}
