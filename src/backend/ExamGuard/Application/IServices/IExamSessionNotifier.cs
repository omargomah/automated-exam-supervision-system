using Application.Notifications.ExamSessionCompleted;

namespace Application.IServices
{
    public interface IExamSessionNotifier
    {
        Task NotifyExamSessionCompletedAsync(
            ExamSessionCompletedDto examSessionCompleted,
            CancellationToken cancellationToken = default);
    }
}
