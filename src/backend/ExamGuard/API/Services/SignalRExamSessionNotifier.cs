using API.Hubs;
using Application.IServices;
using Application.Notifications.ExamSessionCompleted;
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
            CancellationToken cancellationToken = default)
        {
            string groupName = ExamSessionHubConstants.GetExamSessionGroupName(examSessionCompleted.SessionId);
            return _hubContext.Clients
                .Group(groupName)
                .ExamSessionCompleted(examSessionCompleted);
        }
    }
}
