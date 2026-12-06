using Application.ClassroomCommandsAndQueries.Commands.CreateClassroom;
using Application.SeatsCommadsAndQueries.Commands.AddSeatsToClassroom;
using Asp.Versioning;
using Domain.Enums;
using Domain.Shared;
using Mapster;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace API.Controllers
{
    [Route("api/v{version:apiVersion}/Classroom")]
    [ApiController]
    [ApiVersion("1.0")]

    public class ClassRoomController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ClassRoomController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [ProducesResponseType(typeof(Result), 201)]
        [ProducesResponseType(typeof(Result), 400)]
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)},{nameof(UserRole.ExamAdmin)}")]
        public async Task<IActionResult> CreateClassroom([FromBody] CreateClassroomCommand command, CancellationToken cancellationToken)
        {

            var result = await _mediator.Send(command, cancellationToken);
            return result.IsSuccess
                ? Created()
                : BadRequest(result);
        }

        [HttpPost("{classroomId:guid}/seats")]
        [ProducesResponseType(typeof(Result<List<Guid>>), 201)]
        [ProducesResponseType(typeof(Result), 400)]
        [ProducesResponseType(typeof(Result), 404)]
        [Authorize(Roles = $"{nameof(UserRole.Supervisor)},{nameof(UserRole.ExamAdmin)}")]
        public async Task<IActionResult> AddSeatsToClassroom(
            [FromRoute] Guid classroomId,
            [FromBody] List<SeatDto> seats,
            CancellationToken cancellationToken)
        {
            var command = seats.BuildAdapter()
                .AddParameters("ClassroomId", classroomId)
                .AdaptToType<AddSeatsToClassroomCommand>();
            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsFail)
            {
                if (result.Error!.Code == "Classroom.NotFound")
                    return NotFound(result);

                return BadRequest(result);
            }

            return StatusCode(StatusCodes.Status201Created, result);
        }
    }
}
