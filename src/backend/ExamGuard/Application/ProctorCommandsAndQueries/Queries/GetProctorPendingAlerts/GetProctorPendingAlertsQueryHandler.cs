using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using Mapster;
using MediatR;

namespace Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts
{
    public class GetProctorPendingAlertsQueryHandler
        : IRequestHandler<GetProctorPendingAlertsQuery, PaginateList<GetProctorPendingAlertsResponse>>
    {
        private readonly IAlertEventRepository _alertEventRepository;

        public GetProctorPendingAlertsQueryHandler(IAlertEventRepository alertEventRepository)
        {
            _alertEventRepository = alertEventRepository;
        }

        public Task<PaginateList<GetProctorPendingAlertsResponse>> Handle(
            GetProctorPendingAlertsQuery request,
            CancellationToken cancellationToken)
        {
            var query = _alertEventRepository.GetQuery()
                .Where(ae => ae.Status == AlertStatus.Pending
                             && ae.ExamSession.Status == ExamSessionStatus.Active
                             && ae.ExamSession.Proctors.Any(p => p.Id == request.ProctorId))
                .OrderByDescending(ae => ae.CreatedAt);

            return _alertEventRepository.ExecutePaginationAsync(
                query.ProjectToType<GetProctorPendingAlertsResponse>(),
                request.Page,
                request.PageSize,
                cancellationToken);
        }
    }
}
