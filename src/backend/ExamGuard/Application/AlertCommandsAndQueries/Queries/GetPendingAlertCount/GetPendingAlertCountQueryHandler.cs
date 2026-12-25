using Domain.Interfaces.IRepositories;
using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.GetPendingAlertCount
{
    public sealed class GetPendingAlertCountQueryHandler : IRequestHandler<GetPendingAlertCountQuery, int>
    {
        private readonly IAlertEventRepository _alertEventRepository;

        public GetPendingAlertCountQueryHandler(IAlertEventRepository alertEventRepository)
        {
            _alertEventRepository = alertEventRepository;
        }

        public async Task<int> Handle(GetPendingAlertCountQuery request, CancellationToken cancellationToken)
        {
            return await _alertEventRepository.CountPendingBySessionAsync(
                request.ExamSessionId,
                cancellationToken);
        }
    }
}

