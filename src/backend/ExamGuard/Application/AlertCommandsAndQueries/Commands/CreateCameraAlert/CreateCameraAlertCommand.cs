using Domain.Enums;
using Domain.Shared;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.AlertCommandsAndQueries.Commands.CreateCameraAlert
{
    public sealed record CreateCameraAlertCommand(
        Guid DeviceId,
        Guid StudentId,
        Guid ExamSessionId,
        VideoAlertType VideoAlertType,
        decimal ConfidenceScore,
        IFormFile Video) : IRequest<Result>;
}
