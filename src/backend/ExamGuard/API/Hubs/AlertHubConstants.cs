namespace API.Hubs
{
    public static class AlertHubConstants
    {
        public const string HubRoute = "/hubs/alerts";
      

        public const string AlertCreatedEvent = "AlertCreated";
        public const string AlertStatusChangedEvent = "AlertStatusChanged";
        public const string ExamSessionAlertsClearedEvent = "ExamSessionAlertsCleared";

        public static string GetExamSessionGroupName(Guid examSessionId) => $"exam-{examSessionId}";
    }
}
