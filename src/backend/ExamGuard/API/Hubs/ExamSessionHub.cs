using Application.AlertCommandsAndQueries.Queries.GetPendingAlertCount;
using Application.AlertCommandsAndQueries.Queries.IsUserAssignedToExamSession;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    [Authorize]
    public sealed class ExamSessionHub : Hub<IExamSessionClient>
    {
        private readonly IMediator _mediator;

        public ExamSessionHub(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task JoinExamSession(Guid examSessionId)
        {
            await EnsureUserAssignedAsync(examSessionId);

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                ExamSessionHubConstants.GetExamSessionGroupName(examSessionId),
                Context.ConnectionAborted);
        }

        public async Task LeaveExamSession(Guid examSessionId)
        {
            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                ExamSessionHubConstants.GetExamSessionGroupName(examSessionId),
                Context.ConnectionAborted);
        }

        public async Task<int> GetPendingAlertCount(Guid examSessionId)
        {
            await EnsureUserAssignedAsync(examSessionId);

            return await _mediator.Send(
                new GetPendingAlertCountQuery(examSessionId),
                Context.ConnectionAborted);
        }

        private async Task EnsureUserAssignedAsync(Guid examSessionId)
        {
            if (Context.User is null)
                throw new HubException("User is not authenticated.");

            Guid userId;
            try
            {
                userId = Context.User.GetUserId();
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new HubException(ex.Message);
            }

            bool isAdmin = Context.User.IsInRole(nameof(UserRole.ExamAdmin));

            bool isAssigned = await _mediator.Send(
                new IsUserAssignedToExamSessionQuery(userId, examSessionId, isAdmin),
                Context.ConnectionAborted);

            if (!isAssigned)
            {
                throw new HubException($"User is not assigned to exam session '{examSessionId}'.");
            }
        }
    }
}
