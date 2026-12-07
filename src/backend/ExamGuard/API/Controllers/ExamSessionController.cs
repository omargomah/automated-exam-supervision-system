using API.Requests;
using Application.ExamSessionCommandsAndQueries.Commands.AddStudentsToExamSession;
using Application.ExamSessionCommandsAndQueries.Commands.CreateExamSession;
using Application.ExamSessionCommandsAndQueries.Queries.GetAllExamSessions;
using Application.ProctorCommandsAndQueries.Queries.GetAllProctors;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;
using Asp.Versioning;
using Domain.Enums;
using Domain.Shared;
using Mapster;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API.Controllers
{
    [Route("api/v{version:apiVersion}/exam-sessions")]
    [ApiController]
    [ApiVersion("1.0")]
    public class ExamSessionController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ExamSessionController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [ProducesResponseType(typeof(Result), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)},{nameof(UserRole.ExamAdmin)}")]
        public async Task<IActionResult> CreateExamSession([FromBody] CreateExamSessionCommandDto commandDto , CancellationToken cancellationToken)
        {   // Get the supervisorId from the current user's claims and add it to the command before sending it to the mediator
            Guid supervisorId =  User.GetUserId();
            Result result = await _mediator.Send(commandDto.BuildAdapter()
                                           .AddParameters("SupervisorId", supervisorId)
                                           .AdaptToType<CreateExamSessionCommand>(), cancellationToken);
            if(result.IsSuccess)
                return Created();

            return BadRequest(result);
        }

        [HttpPost("{examSessionId:guid}/students")]
        [ProducesResponseType(typeof(Result<List<Guid>>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)},{nameof(UserRole.ExamAdmin)}")]
        public async Task<IActionResult> AddStudentsToExamSession(
            [FromRoute] Guid examSessionId,
            [FromBody] List<ExamSessionStudentDto> students,
            CancellationToken cancellationToken)
        {
            var command = students.BuildAdapter()
                .AddParameters("ExamSessionId", examSessionId)
                .AdaptToType<AddStudentsToExamSessionCommand>();

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsFail)
            {
                if (result.Error!.Code == "ExamSession.NotFound")
                    return NotFound(result);

                return BadRequest(result);
            }

            return StatusCode(StatusCodes.Status201Created, result);
        }

        [HttpGet]
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)},{nameof(UserRole.ExamAdmin)}")]
        [ProducesResponseType(typeof(PaginateList<GetAllExamSessionsResponse>), StatusCodes.Status201Created)]
        public async Task<ActionResult<PaginateList<GetAllExamSessionsResponse>>> GetAllExamSessions([FromQuery]GetAllExamSessionsQuery query, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(query, cancellationToken));                        
        }
        [HttpGet("active-exam-sessions-of-proctor")]
        [Authorize(Roles = nameof(UserRole.Proctor))]
        [ProducesResponseType(typeof(PaginateList<GetProctorActiveExamSessionsResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PaginateList<GetProctorActiveExamSessionsResponse>>> GetMyActiveExamSessions(
        [FromQuery] GetProctorActiveExamSessionsRequest request,
        CancellationToken cancellationToken = default)
        {
            Guid proctorId = User.GetUserId();
            var query = request.BuildAdapter()
                .AddParameters("ProctorId", proctorId)
                .AdaptToType<GetProctorActiveExamSessionsQuery>();
            return Ok(await _mediator.Send(query, cancellationToken));
        }

    }
}
