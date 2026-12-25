using API.Requests;
using Application.AlertCommandsAndQueries.Commands.ReviewAlert;
using Application.AlertCommandsAndQueries.Queries.GetAlertDetails;
using Application.ProctorCommandsAndQueries.Queries.GetProctorPendingAlerts;
using Asp.Versioning;
using Domain.Enums;
using Domain.Shared;
using Mapster;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/v{version:apiVersion}/alerts")]
    [ApiController]
    [ApiVersion("1.0")]
    public class AlertsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AlertsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("{alertId:guid}")]
        [Authorize(Roles = nameof(UserRole.Proctor))]
        [ProducesResponseType(typeof(Result<GetAlertDetailsResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<Result<GetAlertDetailsResponse>>> GetAlertDetails(
            [FromRoute] Guid alertId,
            CancellationToken cancellationToken = default)
        {
            var result = await _mediator.Send(new GetAlertDetailsQuery(alertId), cancellationToken);
            
            return Ok(result);
        }

        [HttpPatch("{alertId:guid}/status")]
        [Authorize(Roles = $"{nameof(UserRole.Proctor)}")]
        [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<Result>> UpdateAlertStatus(
            [FromRoute] Guid alertId,
            [FromBody] UpdateAlertStatusRequest request,
            CancellationToken cancellationToken = default)
        {
            Guid proctorId = User.GetUserId();
            var command = request.BuildAdapter()
                .AddParameters("AlertId", alertId)
                .AddParameters("ReviewerId", proctorId)
                .AdaptToType<ReviewAlertCommand>();

            Result result = await _mediator.Send(command, cancellationToken);

            if (result.IsFail)
            {
                if (result.Error?.Code == "ReviewAlert.AlreadyReviewed")
                    return Conflict(result);

                return BadRequest(result);
            }

            return Ok(result);
        }
        [HttpGet("pending-alerts-of-proctor")]
        [Authorize(Roles = nameof(UserRole.Proctor))]
        [ProducesResponseType(typeof(PaginateList<GetProctorPendingAlertsResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PaginateList<GetProctorPendingAlertsResponse>>> GetMyPendingAlerts(
        [FromQuery] GetProctorPendingAlertsRequest request,
        CancellationToken cancellationToken = default)
        {
            Guid proctorId = User.GetUserId();
            var query = request.BuildAdapter()
                .AddParameters("ProctorId", proctorId)
                .AdaptToType<GetProctorPendingAlertsQuery>();
            return Ok(await _mediator.Send(query, cancellationToken));
        }

    }
}
