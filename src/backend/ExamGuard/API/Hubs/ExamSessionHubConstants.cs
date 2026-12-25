namespace API.Hubs
{
    public static class ExamSessionHubConstants
    {
        public const string HubRoute = "/hubs/exam-sessions";
        public const string ExamSessionStartedEvent = "ExamSessionStarted";
        public const string ExamSessionCompletedEvent = "ExamSessionCompleted";
        public const string PendingAlertsIncreasedEvent = "PendingAlertsIncreased";
        public const string PendingAlertsDecreasedEvent = "PendingAlertsDecreased";

        public static string GetExamSessionGroupName(Guid examSessionId) => $"exam-session-{examSessionId}";
    }
}
