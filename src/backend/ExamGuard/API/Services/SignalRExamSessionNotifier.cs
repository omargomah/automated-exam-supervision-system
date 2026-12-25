using API.Hubs;
using Application.IServices;
using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.PendingAlertsChanged;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Microsoft.AspNetCore.SignalR;

namespace API.Services
{
    public sealed class SignalRExamSessionNotifier : IExamSessionNotifier
    {
        private readonly IHubContext<ExamSessionHub, IExamSessionClient> _hubContext;

        public SignalRExamSessionNotifier(IHubContext<ExamSessionHub, IExamSessionClient> hubContext)
        {
            _hubContext = hubContext;
        }

        public Task NotifyExamSessionCompletedAsync(
            ExamSessionCompletedDto examSessionCompleted,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default)
        {
            if (recipientUserIds.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients
                .Users(recipientUserIds.ToUserIds())
                .ExamSessionCompleted(examSessionCompleted);
        }

        public Task NotifyExamSessionStartedAsync(
            GetProctorActiveExamSessionsResponse examSessionStarted,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default)
        {
            if (recipientUserIds.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients
                .Users(recipientUserIds.ToUserIds())
                .ExamSessionStarted(examSessionStarted);
        }

        public Task NotifyPendingAlertsIncreasedAsync(
            PendingAlertsChangedDto pendingAlertsChanged,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default)
        {
            if (recipientUserIds.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients
                .Users(recipientUserIds.ToUserIds())
                .PendingAlertsIncreased(pendingAlertsChanged);
        }

        public Task NotifyPendingAlertsDecreasedAsync(
            PendingAlertsChangedDto pendingAlertsChanged,
            IReadOnlyList<Guid> recipientUserIds,
            CancellationToken cancellationToken = default)
        {
            if (recipientUserIds.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients
                .Users(recipientUserIds.ToUserIds())
                .PendingAlertsDecreased(pendingAlertsChanged);
        }
    }
}
