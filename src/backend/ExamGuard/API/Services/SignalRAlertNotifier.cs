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

        public Task NotifyAlertCreatedAsync(AlertNotificationDto alert, CancellationToken cancellationToken = default)
        {
            string groupName = AlertHubConstants.GetExamSessionGroupName(alert.ExamSessionId);
            return _hubContext.Clients
                .Group(groupName)
                .SendAsync(AlertHubConstants.AlertCreatedEvent, alert, cancellationToken);
        }

        public Task NotifyAlertStatusChangedAsync(AlertStatusChangedDto statusChanged, CancellationToken cancellationToken = default)
        {
            string groupName = AlertHubConstants.GetExamSessionGroupName(statusChanged.ExamSessionId);
            return _hubContext.Clients
                .Group(groupName)
                .SendAsync(AlertHubConstants.AlertStatusChangedEvent, statusChanged, cancellationToken);
        }

        public Task NotifyExamSessionAlertsClearedAsync(ExamSessionAlertsClearedDto alertsCleared, CancellationToken cancellationToken = default)
        {
            string groupName = AlertHubConstants.GetExamSessionGroupName(alertsCleared.SessionId);
            return _hubContext.Clients
                .Group(groupName)
                .SendAsync(AlertHubConstants.ExamSessionAlertsClearedEvent, alertsCleared, cancellationToken);
        }
    }
}
