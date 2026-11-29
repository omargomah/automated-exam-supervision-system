namespace Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions
{
    public sealed record GetProctorActiveExamSessionsResponse(
        Guid ExamSessionId,
        string SessionTitle,
        string ClassroomName,
        int NumberOfStudents,
        int NumberOfAlerts);
}
