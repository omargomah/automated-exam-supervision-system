using System.Net;
using Application.IServices;
using Domain.Enums;
using Infrastructure.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly IOptionsSnapshot<EmailOptions> _mailOptions;

        public EmailService(IOptionsSnapshot<EmailOptions> mailOptions)
        {
            _mailOptions = mailOptions;
        }
        public async Task SendEmailAsync(MimeMessage mailMessage, CancellationToken cancellationToken)
        {
            string host = _mailOptions.Value.EmailHost;
            int port = _mailOptions.Value.EmailPort;
            string userName = _mailOptions.Value.EmailUsername;
            string emailPassword = _mailOptions.Value.EmailPassword;
            var socketOptions = port switch
            {
                465 => SecureSocketOptions.SslOnConnect,
                587 => SecureSocketOptions.StartTls,
                25 => SecureSocketOptions.StartTlsWhenAvailable,
                _ => SecureSocketOptions.Auto
            };
            SmtpClient smtpClient = new SmtpClient();
            await smtpClient.ConnectAsync(host, port, socketOptions, cancellationToken);
            await smtpClient.AuthenticateAsync(userName, emailPassword, cancellationToken);
            await smtpClient.SendAsync(mailMessage, cancellationToken);
            await smtpClient.DisconnectAsync(true, cancellationToken);
        }
        private MimeMessage CreateMimeMessage(string to, string subject, string body)
        {
            string userName = _mailOptions.Value.EmailUsername;
            BodyBuilder bodyBuilder = new BodyBuilder() { HtmlBody = body };
            MimeMessage mimeMessage = new MimeMessage()
            {
                Body = bodyBuilder.ToMessageBody(),
                Subject = subject,
            };
            mimeMessage.To.Add(MailboxAddress.Parse(to));
            mimeMessage.From.Add(new MailboxAddress("ExamGuard", userName));

            return mimeMessage;
        }
        public async Task SendResetPasswordEmailAsync(string to, string confirmationLink, CancellationToken cancellationToken)
        {
            string body = $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Reset Your Password</title>
    <style>
        @media only screen and (max-width: 600px) {{
            .email-container {{ width: 100% !important; border-radius: 0 !important; }}
            .email-body {{ padding: 28px 20px !important; }}
            .cta-button {{ display: block !important; width: 100% !important; box-sizing: border-box !important; text-align: center !important; }}
        }}
    </style>
</head>
<body style=""margin: 0; padding: 0; background-color: #f4f6f9; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; color: #1f2937;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #f4f6f9; padding: 24px 12px;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" class=""email-container"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 560px; background-color: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);"">
                    <tr>
                        <td style=""background-color: #1e293b; padding: 24px 32px; text-align: center;"">
                            <span style=""font-size: 20px; font-weight: 700; color: #ffffff; letter-spacing: 0.5px;"">ExamGuard</span>
                        </td>
                    </tr>
                    <tr>
                        <td class=""email-body"" style=""padding: 36px 32px;"">
                            <h1 style=""margin: 0 0 16px; font-size: 22px; font-weight: 700; color: #111827; line-height: 1.3;"">Reset your password</h1>
                            <p style=""margin: 0 0 24px; font-size: 15px; line-height: 1.6; color: #4b5563;"">
                                We received a request to reset the password for your ExamGuard account. Tap the button below to choose a new password.
                            </p>
                            <table role=""presentation"" cellspacing=""0"" cellpadding=""0"" border=""0"" width=""100%"" style=""margin-bottom: 24px;"">
                                <tr>
                                    <td align=""center"">
                                        <a href=""{confirmationLink}"" class=""cta-button"" style=""display: inline-block; background-color: #2563eb; color: #ffffff; text-decoration: none; font-size: 15px; font-weight: 600; padding: 14px 28px; border-radius: 8px;"">Reset Password</a>
                                    </td>
                                </tr>
                            </table>
                            <p style=""margin: 0 0 8px; font-size: 13px; line-height: 1.5; color: #6b7280;"">
                                If the button doesn't work, copy and paste this link into your browser:
                            </p>
                            <p style=""margin: 0 0 24px; font-size: 12px; line-height: 1.5; color: #2563eb; word-break: break-all;"">
                                <a href=""{confirmationLink}"" style=""color: #2563eb; text-decoration: underline;"">{confirmationLink}</a>
                            </p>
                            <hr style=""border: none; border-top: 1px solid #e5e7eb; margin: 24px 0;"">
                            <p style=""margin: 0; font-size: 13px; line-height: 1.5; color: #6b7280;"">
                                If you didn't request a password reset, you can safely ignore this email. Your password will remain unchanged.
                            </p>
                        </td>
                    </tr>
                    <tr>
                        <td style=""background-color: #f9fafb; padding: 16px 32px; text-align: center; font-size: 12px; color: #9ca3af;"">
                            &copy; ExamGuard Automated Exam Supervision System
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
            string subject = "Reset Your ExamGuard Password";
            MimeMessage mailMessage = CreateMimeMessage(to, subject, body);
            await SendEmailAsync(mailMessage, cancellationToken);
        }
        public async Task SendConfirmEmailAsync(string to, string confirmationLink, CancellationToken cancellationToken)
        {
            string body = $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Confirm Your Email</title>
    <style>
        @media only screen and (max-width: 600px) {{
            .email-container {{ width: 100% !important; border-radius: 0 !important; }}
            .email-body {{ padding: 28px 20px !important; }}
            .cta-button {{ display: block !important; width: 100% !important; box-sizing: border-box !important; text-align: center !important; }}
        }}
    </style>
</head>
<body style=""margin: 0; padding: 0; background-color: #f4f6f9; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; color: #1f2937;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #f4f6f9; padding: 24px 12px;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" class=""email-container"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 560px; background-color: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);"">
                    <tr>
                        <td style=""background-color: #1e293b; padding: 24px 32px; text-align: center;"">
                            <span style=""font-size: 20px; font-weight: 700; color: #ffffff; letter-spacing: 0.5px;"">ExamGuard</span>
                        </td>
                    </tr>
                    <tr>
                        <td class=""email-body"" style=""padding: 36px 32px;"">
                            <h1 style=""margin: 0 0 16px; font-size: 22px; font-weight: 700; color: #111827; line-height: 1.3;"">Confirm your email address</h1>
                            <p style=""margin: 0 0 24px; font-size: 15px; line-height: 1.6; color: #4b5563;"">
                                Welcome to ExamGuard! Please verify your email address to activate your account and get started.
                            </p>
                            <table role=""presentation"" cellspacing=""0"" cellpadding=""0"" border=""0"" width=""100%"" style=""margin-bottom: 24px;"">
                                <tr>
                                    <td align=""center"">
                                        <a href=""{confirmationLink}"" class=""cta-button"" style=""display: inline-block; background-color: #16a34a; color: #ffffff; text-decoration: none; font-size: 15px; font-weight: 600; padding: 14px 28px; border-radius: 8px;"">Confirm Email Address</a>
                                    </td>
                                </tr>
                            </table>
                            <p style=""margin: 0 0 8px; font-size: 13px; line-height: 1.5; color: #6b7280;"">
                                If the button doesn't work, copy and paste this link into your browser:
                            </p>
                            <p style=""margin: 0 0 24px; font-size: 12px; line-height: 1.5; color: #2563eb; word-break: break-all;"">
                                <a href=""{confirmationLink}"" style=""color: #2563eb; text-decoration: underline;"">{confirmationLink}</a>
                            </p>
                            <hr style=""border: none; border-top: 1px solid #e5e7eb; margin: 24px 0;"">
                            <p style=""margin: 0; font-size: 13px; line-height: 1.5; color: #6b7280;"">
                                If you didn't create an ExamGuard account, you can safely ignore this email.
                            </p>
                        </td>
                    </tr>
                    <tr>
                        <td style=""background-color: #f9fafb; padding: 16px 32px; text-align: center; font-size: 12px; color: #9ca3af;"">
                            &copy; ExamGuard Automated Exam Supervision System
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
            string subject = "Confirm Your ExamGuard Email Address";
            MimeMessage mailMessage = CreateMimeMessage(to, subject, body);
            await SendEmailAsync(mailMessage, cancellationToken);
        }

        public async Task SendWarningEmailThatRefreshTokenStealAsync(string to, CancellationToken cancellationToken)
        {
            string body = $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Security Alert</title>
    <style>
        @media only screen and (max-width: 600px) {{
            .email-container {{ width: 100% !important; border-radius: 0 !important; }}
            .email-body {{ padding: 28px 20px !important; }}
        }}
    </style>
</head>
<body style=""margin: 0; padding: 0; background-color: #f4f6f9; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; color: #1f2937;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #f4f6f9; padding: 24px 12px;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" class=""email-container"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 560px; background-color: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);"">
                    <tr>
                        <td style=""background-color: #991b1b; padding: 24px 32px; text-align: center;"">
                            <span style=""font-size: 20px; font-weight: 700; color: #ffffff; letter-spacing: 0.5px;"">ExamGuard Security</span>
                        </td>
                    </tr>
                    <tr>
                        <td class=""email-body"" style=""padding: 36px 32px;"">
                            <div style=""display: inline-block; background-color: #fef2f2; color: #b91c1c; font-size: 12px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.6px; padding: 6px 12px; border-radius: 999px; margin-bottom: 16px;"">
                                Urgent Security Alert
                            </div>
                            <h1 style=""margin: 0 0 16px; font-size: 22px; font-weight: 700; color: #111827; line-height: 1.3;"">Suspicious session activity detected</h1>
                            <p style=""margin: 0 0 20px; font-size: 15px; line-height: 1.6; color: #4b5563;"">
                                We detected potentially compromised refresh token activity on your ExamGuard account. For your protection, affected sessions have been invalidated.
                            </p>
                            <div style=""background-color: #fef2f2; border-left: 4px solid #dc2626; padding: 16px; border-radius: 6px; margin-bottom: 24px;"">
                                <p style=""margin: 0; font-size: 14px; line-height: 1.6; color: #7f1d1d;"">
                                    <strong>Recommended action:</strong> Reset your password immediately and ensure you are not reusing passwords across other services.
                                </p>
                            </div>
                            <hr style=""border: none; border-top: 1px solid #e5e7eb; margin: 24px 0;"">
                            <p style=""margin: 0; font-size: 13px; line-height: 1.5; color: #6b7280;"">
                                If you need assistance securing your account, please contact your system administrator immediately.
                            </p>
                        </td>
                    </tr>
                    <tr>
                        <td style=""background-color: #f9fafb; padding: 16px 32px; text-align: center; font-size: 12px; color: #9ca3af;"">
                            &copy; ExamGuard Automated Exam Supervision System
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
            string subject = "Security Alert: Immediate Password Reset Required";
            MimeMessage mailMessage = CreateMimeMessage(to, subject, body);
            await SendEmailAsync(mailMessage, cancellationToken);
        }

        public async Task SendAlertReviewEmailAsync(
            string to,
            Guid alertId,
            string examSessionTitle,
            string classroomName,
            AlertStatus status,
            string? reviewerNote,
            DateTime reviewedAt,
            CancellationToken cancellationToken)
        {
            string encodedTitle = WebUtility.HtmlEncode(examSessionTitle);
            string encodedClassroom = WebUtility.HtmlEncode(classroomName);
            string encodedNote = string.IsNullOrWhiteSpace(reviewerNote)
                ? "None"
                : WebUtility.HtmlEncode(reviewerNote);

            (string badgeBg, string badgeText, string headerAccent) = status switch
            {
                AlertStatus.Confirmed => ("#fef2f2", "#b91c1c", "#dc2626"),
                AlertStatus.Rejected => ("#f0fdf4", "#15803d", "#16a34a"),
                _ => ("#fffbeb", "#b45309", "#d97706")
            };

            string subject = $"ExamGuard Alert {status}: {examSessionTitle}";
            string body = $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Exam Alert Review Notification</title>
    <style>
        @media only screen and (max-width: 600px) {{
            .email-container {{ width: 100% !important; border-radius: 0 !important; }}
            .email-body {{ padding: 28px 20px !important; }}
            .detail-label, .detail-value {{ display: block !important; width: 100% !important; text-align: left !important; }}
            .detail-label {{ padding-bottom: 2px !important; }}
            .detail-value {{ padding-top: 0 !important; }}
        }}
    </style>
</head>
<body style=""margin: 0; padding: 0; background-color: #f4f6f9; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; color: #1f2937;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #f4f6f9; padding: 24px 12px;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" class=""email-container"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 560px; background-color: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);"">
                    <tr>
                        <td style=""background-color: #1e293b; padding: 24px 32px; text-align: center; border-bottom: 4px solid {headerAccent};"">
                            <span style=""font-size: 20px; font-weight: 700; color: #ffffff; letter-spacing: 0.5px;"">ExamGuard</span>
                        </td>
                    </tr>
                    <tr>
                        <td class=""email-body"" style=""padding: 36px 32px;"">
                            <div style=""display: inline-block; background-color: {badgeBg}; color: {badgeText}; font-size: 12px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.6px; padding: 6px 12px; border-radius: 999px; margin-bottom: 16px;"">
                                Status: {status}
                            </div>
                            <h1 style=""margin: 0 0 12px; font-size: 22px; font-weight: 700; color: #111827; line-height: 1.3;"">Exam Alert Review Notification</h1>
                            <p style=""margin: 0 0 24px; font-size: 15px; line-height: 1.6; color: #4b5563;"">
                                An exam supervision alert has been reviewed. Here are the details:
                            </p>

                            <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; margin-bottom: 20px;"">
                                <tr>
                                    <td class=""detail-label"" style=""padding: 12px 16px; font-size: 13px; font-weight: 600; color: #64748b; border-bottom: 1px solid #e2e8f0; width: 38%;"">Exam Session</td>
                                    <td class=""detail-value"" style=""padding: 12px 16px; font-size: 14px; font-weight: 600; color: #0f172a; border-bottom: 1px solid #e2e8f0; text-align: right; word-break: break-word;"">{encodedTitle}</td>
                                </tr>
                                <tr>
                                    <td class=""detail-label"" style=""padding: 12px 16px; font-size: 13px; font-weight: 600; color: #64748b; border-bottom: 1px solid #e2e8f0; width: 38%;"">Classroom</td>
                                    <td class=""detail-value"" style=""padding: 12px 16px; font-size: 14px; color: #1e293b; border-bottom: 1px solid #e2e8f0; text-align: right; word-break: break-word;"">{encodedClassroom}</td>
                                </tr>
                                <tr>
                                    <td class=""detail-label"" style=""padding: 12px 16px; font-size: 13px; font-weight: 600; color: #64748b; border-bottom: 1px solid #e2e8f0; width: 38%;"">Reviewed At (UTC)</td>
                                    <td class=""detail-value"" style=""padding: 12px 16px; font-size: 14px; color: #1e293b; border-bottom: 1px solid #e2e8f0; text-align: right;"">{reviewedAt:yyyy-MM-dd HH:mm:ss}</td>
                                </tr>
                                <tr>
                                    <td class=""detail-label"" style=""padding: 12px 16px; font-size: 13px; font-weight: 600; color: #64748b; width: 38%;"">Alert ID</td>
                                    <td class=""detail-value"" style=""padding: 12px 16px; font-size: 12px; font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace; color: #475569; text-align: right; word-break: break-all;"">{alertId}</td>
                                </tr>
                            </table>

                            <div style=""background-color: #f9fafb; border-left: 4px solid {headerAccent}; padding: 14px 16px; border-radius: 6px; margin-bottom: 24px;"">
                                <div style=""font-size: 12px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.5px; color: #6b7280; margin-bottom: 6px;"">Reviewer Note</div>
                                <p style=""margin: 0; font-size: 14px; line-height: 1.6; color: #374151; word-break: break-word;"">{encodedNote}</p>
                            </div>

                            <hr style=""border: none; border-top: 1px solid #e5e7eb; margin: 24px 0;"">
                            <p style=""margin: 0; font-size: 13px; line-height: 1.5; color: #6b7280;"">
                                This is an automated notification from ExamGuard. Please do not reply directly to this email.
                            </p>
                        </td>
                    </tr>
                    <tr>
                        <td style=""background-color: #f9fafb; padding: 16px 32px; text-align: center; font-size: 12px; color: #9ca3af;"">
                            &copy; ExamGuard Automated Exam Supervision System
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";

            MimeMessage mailMessage = CreateMimeMessage(to, subject, body);
            await SendEmailAsync(mailMessage, cancellationToken);
        }

    }
}
