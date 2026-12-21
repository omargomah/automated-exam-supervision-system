using Domain.Shared;
using MediatR;

namespace Application.ExamSessionCommandsAndQueries.Commands.CompleteExpiredExamSessions
{
    public sealed record CompleteExpiredExamSessionsCommand() : IRequest<Result<int>>;
}
