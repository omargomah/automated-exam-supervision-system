namespace API.Requests
{
    public sealed record AddStudentToExamSessionRequest(Guid StudentId, Guid SeatId);
}
