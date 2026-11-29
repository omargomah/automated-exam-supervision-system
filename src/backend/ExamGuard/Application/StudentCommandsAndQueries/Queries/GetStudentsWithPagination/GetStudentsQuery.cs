using Domain.Shared;
using Domain.ValueObjects;
using MediatR;

namespace Application.StudentCommandsAndQueries.Queries.GetStudentsWithPagination
{
    public sealed record PaginatedStudentsResponse(
        Guid Id,
        string FullName,
        string? StudentCode,
        string? Email,
        MediaFile ImageUrl
    );

    public record GetStudentsQuery(
        int PageNumber = 1,
        int PageSize = 10,
        string? Search = null,
        string? StudentCode = null
    ) : IRequest<PaginateList<PaginatedStudentsResponse>>;
}
