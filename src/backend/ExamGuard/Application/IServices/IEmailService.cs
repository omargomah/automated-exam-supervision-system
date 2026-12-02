using Domain.Enums;

namespace Application.IServices
{
    public interface IEmailService
    {
        Task SendConfirmEmailAsync(string to, string confirmationLink, CancellationToken cancellationToken);
        Task SendResetPasswordEmailAsync(string to, string confirmationLink, CancellationToken cancellationToken);
        Task SendWarningEmailThatRefreshTokenStealAsync(string to, CancellationToken cancellationToken);
        Task SendAlertReviewEmailAsync(
            string to,
            Guid alertId,
            string examSessionTitle,
            string classroomName,
            AlertStatus status,
            string? reviewerNote,
            DateTime reviewedAt,
            CancellationToken cancellationToken);
    }

}
