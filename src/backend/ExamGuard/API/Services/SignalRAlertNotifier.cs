using API.Hubs;
using Application.IServices;
using Application.Notifications.AlertCreated;
using Application.Notifications.AlertStatusChanged;
using Application.Notifications.ExamSessionCompleted;
using Microsoft.AspNetCore.SignalR;

namespace API.Services
{
    public sealed class SignalRAlertNotifier : IAlertNotifier
    {
        private readonly IHubContext<AlertHub> _hubContext;

        public SignalRAlertNotifier(IHubContext<AlertHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public Task NotifyAlertCreatedAsync(AlertNotificationDto alert, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default)
        {
            if (recipientUserIds.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients
                .Users(recipientUserIds.ToUserIds())
                .SendAsync(AlertHubConstants.AlertCreatedEvent, alert, cancellationToken);
        }

        public Task NotifyAlertStatusChangedAsync(AlertStatusChangedDto statusChanged, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default)
        {
            if (recipientUserIds.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients
                .Users(recipientUserIds.ToUserIds())
                .SendAsync(AlertHubConstants.AlertStatusChangedEvent, statusChanged, cancellationToken);
        }

        public Task NotifyExamSessionAlertsClearedAsync(ExamSessionAlertsClearedDto alertsCleared, IReadOnlyList<Guid> recipientUserIds, CancellationToken cancellationToken = default)
        {
            if (recipientUserIds.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients
                .Users(recipientUserIds.ToUserIds())
                .SendAsync(AlertHubConstants.ExamSessionAlertsClearedEvent, alertsCleared, cancellationToken);
        }
    }
}
