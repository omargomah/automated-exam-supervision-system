using Domain.Shared;
using MediatR;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession
{
    public sealed record AddProctorToExamSessionCommand(
        Guid ExamSessionId,
        List<Guid> ProctorIds) : IRequest<Result>;
}
