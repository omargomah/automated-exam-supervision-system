using Domain.Interfaces.IRepositories;
using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.IsUserAssignedToExamSession
{
    public sealed class IsUserAssignedToExamSessionQueryHandler
        : IRequestHandler<IsUserAssignedToExamSessionQuery, bool>
    {
        private readonly IExamSessionRepository _examSessionRepository;

        public IsUserAssignedToExamSessionQueryHandler(IExamSessionRepository examSessionRepository)
        {
            _examSessionRepository = examSessionRepository;
        }

        public async Task<bool> Handle(IsUserAssignedToExamSessionQuery request, CancellationToken cancellationToken)
        {
            if (request.IsAdmin)
            {
                return true;
            }

            return await _examSessionRepository.IsUserAssignedToSessionAsync(
                request.UserId,
                request.ExamSessionId,
                cancellationToken);
        }
    }
}
