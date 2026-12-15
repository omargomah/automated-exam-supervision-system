using Domain.Shared;
using MediatR;

namespace Application.ExamSessionCommandsAndQueries.Commands.AddProctorToExamSession
{
    public sealed record AddProctorToExamSessionCommand(
        Guid ExamSessionId,
        Guid ProctorId) : IRequest<Result>;
}
