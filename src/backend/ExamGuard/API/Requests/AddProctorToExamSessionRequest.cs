namespace API.Requests
{
    public sealed record AddProctorToExamSessionRequest(List<Guid> ProctorIds);
}
