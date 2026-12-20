using API.Requests;
using Application.TelemetryCommandsAndQueries.Commands.IngestTelemetry;
using Asp.Versioning;
using Domain.Shared;
using Mapster;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Crypto;

namespace API.Controllers
{
    [ApiController]
    [Route("api/v{version:apiVersion}/telemetry")]
    [ApiVersion("1.0")]

    public sealed class TelemetryController : ControllerBase
    {

        private readonly IMediator _mediator;
        private readonly ILogger<TelemetryController> _logger;

        public TelemetryController(IMediator mediator, ILogger<TelemetryController> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        [HttpPost("ingest")]
        [ProducesResponseType(typeof(IngestTelemetryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(Error), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
        [AllowAnonymous]
        public async Task<IActionResult> Ingest(
            [FromBody] IngestTelemetryRequest request,
            CancellationToken cancellationToken = default)
        {
            string? remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString();

            var command = request.BuildAdapter()
                .AddParameters("RemoteIpAddress", remoteIp)
                .AdaptToType<IngestTelemetryCommand>();

            Result<IngestTelemetryResponse> result = await _mediator.Send(command, cancellationToken);

            if (result.IsFail)
            {
                Error error = result.Error!;

                if (error.Code == TelemetryErrors.InvalidCredentials.Code)
                {
                    _logger.LogDebug("Telemetry ingest rejected: invalid credentials.");
                    return Unauthorized(error);
                }

                if (error.Code == TelemetryErrors.NodeInactive.Code)
                {
                    _logger.LogDebug("Telemetry ingest rejected: inactive node.");
                    return StatusCode(StatusCodes.Status403Forbidden, error);
                }

                _logger.LogDebug("Telemetry ingest failed with error code {ErrorCode}.", error.Code);
                return BadRequest(error);
            }

            if (Guid.TryParse(request.DeviceId, out Guid nodeId))
            {
                _logger.LogDebug(
                    "Telemetry ingest accepted for node {NodeId}. AlertCreated={AlertCreated}.",
                    nodeId,
                    result.Value!.AlertCreated);
            }

            return Ok(result.Value);
        }
    }
}
