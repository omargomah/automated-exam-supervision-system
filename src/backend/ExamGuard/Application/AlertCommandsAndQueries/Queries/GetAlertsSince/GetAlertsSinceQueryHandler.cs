using Application.Notifications.AlertCreated;
using Domain.Interfaces.IRepositories;
using MediatR;

namespace Application.AlertCommandsAndQueries.Queries.GetAlertsSince
{
    public sealed class GetAlertsSinceQueryHandler
        : IRequestHandler<GetAlertsSinceQuery, IReadOnlyList<AlertNotificationDto>>
    {
        private const int MaxAlertsCount = 100;

        private readonly IAlertEventRepository _alertEventRepository;

        public GetAlertsSinceQueryHandler(IAlertEventRepository alertEventRepository)
        {
            _alertEventRepository = alertEventRepository;
        }

        public async Task<IReadOnlyList<AlertNotificationDto>> Handle(
            GetAlertsSinceQuery request,
            CancellationToken cancellationToken)
        {
            DateTime sinceUtc = request.Since.Kind switch
            {
                DateTimeKind.Utc => request.Since,
                DateTimeKind.Local => request.Since.ToUniversalTime(),
                _ => DateTime.SpecifyKind(request.Since, DateTimeKind.Utc)
            };

            return await _alertEventRepository.GetAlertsSinceAsync<AlertNotificationDto>(
                request.ExamSessionId,
                sinceUtc,
                MaxAlertsCount,
                cancellationToken);
        }
    }
}
