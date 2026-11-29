using Domain.Enums;
using Domain.Interfaces.IRepositories;
using Domain.Shared;
using Mapster;
using MediatR;

namespace Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions
{
    public class GetProctorActiveExamSessionsQueryHandler
        : IRequestHandler<GetProctorActiveExamSessionsQuery, PaginateList<GetProctorActiveExamSessionsResponse>>
    {
        private readonly IExamSessionRepository _examSessionRepository;

        public GetProctorActiveExamSessionsQueryHandler(IExamSessionRepository examSessionRepository)
        {
            _examSessionRepository = examSessionRepository;
        }

        public Task<PaginateList<GetProctorActiveExamSessionsResponse>> Handle(
            GetProctorActiveExamSessionsQuery request,
            CancellationToken cancellationToken)
        {
            var query = _examSessionRepository.GetQuery()
                .Where(es => es.Status == ExamSessionStatus.Active
                             && es.Proctors.Any(p => p.Id == request.ProctorId))
                .OrderByDescending(es => es.StartTime);

            return _examSessionRepository.ExecutePaginationAsync(
                query.ProjectToType<GetProctorActiveExamSessionsResponse>(),
                request.Page,
                request.PageSize,
                cancellationToken);
        }
    }
}
