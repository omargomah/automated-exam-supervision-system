using Domain.Shared;
using MediatR;

namespace Application.ExamSessionCommandsAndQueries.Commands.StartDueExamSessions
{
    public sealed record StartDueExamSessionsCommand() : IRequest<Result<int>>;
}
