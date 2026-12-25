using Application.Notifications.ExamSessionCompleted;
using Application.Notifications.PendingAlertsChanged;
using Application.ProctorCommandsAndQueries.Queries.GetProctorActiveExamSessions;

namespace API.Hubs
{
    public interface IExamSessionClient
    {
        Task ExamSessionCompleted(ExamSessionCompletedDto payload);
        Task ExamSessionStarted(GetProctorActiveExamSessionsResponse payload);
        Task PendingAlertsIncreased(PendingAlertsChangedDto payload);
        Task PendingAlertsDecreased(PendingAlertsChangedDto payload);
    }
}
