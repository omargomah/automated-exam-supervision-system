using Application.StudentCommandsAndQueries.Commands.CreateStudent;
using Application.StudentCommandsAndQueries.Queries.GetStudentsWithPagination;
using Asp.Versioning;
using Domain.Enums;
using Domain.Shared;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/v{version:apiVersion}/student")]
    [ApiController]
    [ApiVersion("1.0")]

    public class StudentsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public StudentsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)},{nameof(UserRole.ExamAdmin)}")]
        [ProducesResponseType(typeof(Result), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateStudent(
            [FromForm] CreateStudentCommand command,
            CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(command, cancellationToken);
            return result.IsSuccess
                ? Created()
                : BadRequest(result);
        }

        [HttpGet("all-students")]
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)},{nameof(UserRole.ExamAdmin)}")]
        [ProducesResponseType(typeof(PaginatedStudentsResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PaginatedStudentsResponse>> GetStudents(
        [FromQuery] GetStudentsQuery query,
        CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(query, cancellationToken));

    }
}
