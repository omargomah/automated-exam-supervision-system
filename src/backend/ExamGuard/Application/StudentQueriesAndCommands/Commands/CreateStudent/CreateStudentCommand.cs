using Domain.Shared;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.StudentQueriesAndCommands.Commands.CreateStudent
{
    public sealed record CreateStudentCommand(
        string FName,
        string LName,
        string StudentCode,
        IFormFile Image
    ) : IRequest<Result>;
}
