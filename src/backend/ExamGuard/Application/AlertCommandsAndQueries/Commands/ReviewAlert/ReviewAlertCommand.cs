using Domain.Enums;
using Domain.Shared;
using MediatR;

namespace Application.AlertCommandsAndQueries.Commands.ReviewAlert
{
    public sealed record ReviewAlertCommand(
        Guid AlertId,
        Guid ReviewerId,
        AlertStatus Status,
        string? ReviewerNote = null) : IRequest<Result>;
}
