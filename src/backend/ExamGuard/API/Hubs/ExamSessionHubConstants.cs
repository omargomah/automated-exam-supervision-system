namespace API.Hubs
{
    public static class ExamSessionHubConstants
    {
        public const string HubRoute = "/hubs/exam-sessions";
        public const string ExamSessionCompletedEvent = "ExamSessionCompleted";

        public static string GetExamSessionGroupName(Guid examSessionId) => $"exam-session-{examSessionId}";
    }
}
