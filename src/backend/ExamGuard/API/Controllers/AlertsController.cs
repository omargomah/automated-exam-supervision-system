using API.Requests;
using Application.AlertCommandsAndQueries.Commands.ReviewAlert;
using Application.AlertCommandsAndQueries.Queries.GetAlertDetails;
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
        [Authorize(Roles = nameof(UserRole.Supervisor))]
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
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)}")]
        [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<Result>> UpdateAlertStatus(
            [FromRoute] Guid alertId,
            [FromBody] UpdateAlertStatusRequest request,
            CancellationToken cancellationToken = default)
        {
            Guid supervisorId = User.GetUserId();
            var command = request.BuildAdapter()
                .AddParameters("AlertId", alertId)
                .AddParameters("ReviewerId", supervisorId)
                .AdaptToType<ReviewAlertCommand>();

            Result result = await _mediator.Send(command, cancellationToken);

            if (result.IsFail)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
