using Application.Notifications.ExamSessionCompleted;

namespace API.Hubs
{
    public interface IExamSessionClient
    {
        Task ExamSessionCompleted(ExamSessionCompletedDto payload);
    }
}
