using Domain.Shared;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.StudentCommandsAndQueries.Commands.CreateStudent
{
    public sealed record CreateStudentCommand(
        string FName,
        string LName,
        string StudentCode,
        IFormFile Image
    ) : IRequest<Result>;
}
