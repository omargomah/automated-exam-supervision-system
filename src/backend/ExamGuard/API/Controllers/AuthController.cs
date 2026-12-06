using Application.Auth.ConfirmEmailCommand;
using Application.Auth.LoginUserCommand;
using Application.Auth.LogoutCommand;
using Application.Auth.RefreshTokenCommand;
using Application.Auth.RegisterExamAdminCommand;
using Application.Auth.CreateUserCommand;
using Application.Auth.ResetPasswordCommand;
using Application.Auth.SendConfirmEmailCommand;
using Application.Auth.SendResetPasswordEmailCommand;
using Asp.Versioning;
using Domain.Shared;
using Infrastructure.Options;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Domain.Enums;
using System.Net;


namespace API.Controllers
{
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiVersion("1.0")]
    public class AuthController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IOptionsSnapshot<JwtOptions> _jwtOptions;

        public AuthController(IMediator mediator,IOptionsSnapshot<JwtOptions> jwtOptions)
        {
            _mediator = mediator;
            _jwtOptions = jwtOptions;
        }

        /// <summary>
        /// Registers a new Exam Admin account.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/register-exam-admin
        ///     {
        ///        "fName": "John",
        ///        "lName": "Doe",
        ///        "email": "john.doe@example.com",
        ///        "password": "Password123!",
        ///        "confirmPassword": "Password123!"
        ///     }
        ///
        /// </remarks>
        /// <param name="command">The Exam Admin registration payload containing user details and credentials.</param>
        /// <param name="cancellationToken">Cancellation token to observe while executing the request.</param>
        /// <returns>A <see cref="Result"/> containing the created result succussed or failed.</returns>
        /// <response code="200">
        /// Attendee registered successfully.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": true,
        /// }
        /// </code>
        /// </response>
        /// <response code="400">
        /// Registration failed due to validation errors (invalid email, password mismatch, or email already exists).
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": false,
        ///   "error": {
        ///     "code": "Auth.EmailAlreadyExists",
        ///     "message": "The provided email is already registered."
        ///   }
        /// }
        /// </code>
        /// </response>
        [HttpPost("register-exam-admin")]
        [ProducesResponseType(typeof(Result), 200)]
        [ProducesResponseType(typeof(Result), 400)]
        public async Task<ActionResult<Result>> RegisterExamAdmin([FromBody] RegisterExamAdminCommand command, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(command, cancellationToken);
            if (result.IsSuccess)
                return Ok(result);
            return BadRequest(result);
        }

        /// <summary>
        /// creates a new user account.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/create-user
        ///     {
        ///        "email": "scdcdscsd@example.com",
        ///        "fname": "Omar",
        ///        "lname": "Gomaa",
        ///        "userrole": "Proctor",
        ///        "password": "Password123!",
        ///        "confirmPassword": "Password123!"
        ///     }
        ///
        /// </remarks>
        /// <param name="command">The User create payload containing user details.</param>
        /// <param name="cancellationToken">Cancellation token to observe while executing the request.</param>
        /// <returns>A <see cref="Result{T}"/> containing the created <see cref="CreateUserCommandResponse"/> details on success.</returns>
        /// <response code="200">
        /// user created successfully.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": true,
        ///   "value": {
        ///        "email": "organizer@example.com",
        ///        "fname": "Omar",
        ///        "lname": "Gomaa",
        ///        "userrole": "Proctor",
        ///   }
        /// }
        /// </code>
        /// </response>
        /// <response code="400">
        /// Registration failed due to validation errors (invalid userRole, invalid name, password mismatch, or duplicate email).
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": false,
        ///   "error": {
        ///     "code": "Auth.InvalidCreationData",
        ///     "message": "email is invalid or already in use."
        ///   }
        /// }
        /// </code>
        /// </response>
        [HttpPost("create-user")]          
        [ProducesResponseType(typeof(Result<CreateUserCommandResponse>), 200)]
        [ProducesResponseType(typeof(Result), 400)]
        [Authorize(Roles = $"{nameof(UserRole.ExamAdmin)}")]
        public async Task<ActionResult<Result<CreateUserCommandResponse>>> CreateUser([FromBody] CreateUserCommand command, CancellationToken cancellationToken)
        {
            
            var result = await _mediator.Send(command, cancellationToken);
            
            if (result.IsSuccess)
                return Ok(result);
            
            return BadRequest(result);
        }

        /// <summary>
        /// Authenticates a user and issues access and refresh tokens.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/login
        ///     {
        ///        "email": "user@example.com",
        ///        "password": "Password123!"
        ///     }
        ///
        /// Upon successful authentication, a secure HttpOnly cookie named "refreshToken" is attached to the response.
        /// </remarks>
        /// <param name="command">Login credentials containing Email and Password.</param>
        /// <param name="cancellationToken">Cancellation token to observe while executing the request.</param>
        /// <returns>A <see cref="Result{T}"/> containing access token and refresh token details on success.</returns>
        /// <response code="200">
        /// Authentication successful. Returns access token and sets HttpOnly refresh token cookie.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": true,
        ///   "value": {
        ///     "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
        ///     "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2ggdG9rZW4..."
        ///   }
        /// }
        /// </code>
        /// </response>
        /// <response code="401">
        /// Authentication failed due to invalid credentials, unverified email, or locked account.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": false,
        ///   "error": {
        ///     "code": "Auth.InvalidCredentials",
        ///     "message": "Invalid email or password."
        ///   }
        /// }
        /// </code>
        /// </response>
        [HttpPost("login")]
        [ProducesResponseType(typeof(Result<LoginResponse>), 200)]
        [ProducesResponseType(typeof(Result), 401)]
        public async Task<ActionResult<Result<LoginResponse>>> Login([FromBody] LoginCommand command, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(command, cancellationToken);
            if (result.IsFail)
                return Unauthorized(result);

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddDays(_jwtOptions.Value.RefreshTokenExpireAfterDays)
            };

            Response.Cookies.Append("refreshToken", result.Value?.RefreshToken!, cookieOptions);

            return Ok(result);
        }

        /// <summary>
        /// Sends an email verification link to the specified user email address.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/send-confirm-email
        ///     {
        ///        "email": "user@example.com"
        ///     }
        ///
        /// </remarks>
        /// <param name="command">Payload containing the recipient's email address.</param>
        /// <param name="cancellationToken">Cancellation token to observe while executing the request.</param>
        /// <returns>An empty <see cref="IActionResult"/> indicating that the request was processed.</returns>
        /// <response code="200">Confirmation email sent or queued successfully.</response>
        [HttpPost]
        [Route("send-confirm-email")]
        [ProducesResponseType(200)]
        public async Task<IActionResult> SendConfirmEmail([FromBody] SendConfirmEmailCommand command, CancellationToken cancellationToken)
        {
            await _mediator.Send(command, cancellationToken);
            return Ok();
        }

        
        /// <summary>
        /// Initiates the password reset process by emailing a password reset link/token.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/send-reset-password-email
        ///     {
        ///        "email": "user@example.com"
        ///     }
        ///
        /// </remarks>
        /// <param name="command">Payload containing the email address of the account requesting a password reset.</param>
        /// <param name="cancellationToken">Cancellation token to observe while executing the request.</param>
        /// <returns>An empty <see cref="IActionResult"/> indicating that the reset password email request was processed.</returns>
        /// <response code="200">Password reset email sent or queued successfully.</response>
        [HttpPost]
        [Route("send-reset-password-email")]
        [ProducesResponseType(200)]
        public async Task<IActionResult> SendResetPasswordEmail([FromBody] SendResetPasswordEmailCommand command, CancellationToken cancellationToken)
        {
            await _mediator.Send(command, cancellationToken);
            return Ok();
        }
    
        /// <summary>
        /// Resets a user's password using a reset token, user ID, and new password.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/reset-password
        ///     {
        ///        "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
        ///        "token": "resetToken123Sample",
        ///        "newPassword": "NewSecurePassword123!",
        ///        "confirmNewPassword": "NewSecurePassword123!"
        ///     }
        ///
        /// </remarks>
        /// <param name="command">Payload containing the userId, token, newPassword, and confirmNewPassword.</param>
        /// <param name="cancellationToken">Cancellation token to observe while executing the request.</param>
        /// <returns>A <see cref="Result"/> indicating success or failure of the password reset operation.</returns>
        /// <response code="200">
        /// Password reset successfully.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": true
        /// }
        /// </code>
        /// </response>
        /// <response code="400">
        /// Password reset failed due to invalid token, expired token, or invalid new password format.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": false,
        ///   "error": {
        ///     "code": "Auth.PasswordResetFailed",
        ///     "message": "Password reset token is invalid or expired."
        ///   }
        /// }
        /// </code>
        /// </response>
        [HttpPost]
        [Route("reset-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(typeof(Result), 400)]
        public async Task<ActionResult<Result>> ResetPassword([FromBody] ResetPasswordCommand command, CancellationToken cancellationToken)
        {
            Result result = await _mediator.Send(command, cancellationToken);
            if (!result.IsSuccess)
                return BadRequest(result);
            return Ok(result);
        }

        /// <summary>
        /// Refreshes JWT access token using the refresh token stored in the HttpOnly cookie.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/refresh
        ///     Cookie: refreshToken=dGhpcyBpcyBhIHJlZnJlc2ggdG9rZW4...
        ///
        /// Automatically reads the "refreshToken" cookie from the request headers and sets a new "refreshToken" cookie on success.
        /// </remarks>
        /// <returns>A <see cref="Result{T}"/> containing new access and refresh tokens on success.</returns>
        /// <response code="200">
        /// Tokens successfully refreshed. Returns new tokens and updates HttpOnly refresh token cookie.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": true,
        ///   "value": {
        ///     "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
        ///     "refreshToken": "newRefreshTokenValue..."
        ///   }
        /// }
        /// </code>
        /// </response>
        /// <response code="401">
        /// Refresh token cookie is missing, invalid, or expired.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": false,
        ///   "error": {
        ///     "code": "Auth.InvalidRefreshToken",
        ///     "message": "Refresh token is invalid or expired."
        ///   }
        /// }
        /// </code>
        /// </response>
        [HttpPost]
        [Route("refresh")]
        [ProducesResponseType(typeof(Result<LoginResponse>), 200)]
        [ProducesResponseType(typeof(Result), 401)]
        public async Task<ActionResult<Result<LoginResponse>>> Refresh()
        {
            string? refreshToken =  Request.Cookies["refreshToken"];
           if(string.IsNullOrWhiteSpace(refreshToken))
                return Unauthorized();
            Result<LoginResponse> refreshResult = await _mediator.Send(new RefreshTokenCommand(refreshToken));
        if(refreshResult.IsFail)
                return Unauthorized(refreshResult);
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddDays(_jwtOptions.Value.RefreshTokenExpireAfterDays)
            };
            Response.Cookies.Append("refreshToken", refreshResult.Value?.RefreshToken!, cookieOptions);
            return Ok(refreshResult);
        }

        /// <summary>
        /// Logs out an authenticated user and revokes their refresh token.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/v1.0/Auth/logout
        ///     Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
        ///     Cookie: refreshToken=dGhpcyBpcyBhIHJlZnJlc2ggdG9rZW4...
        ///
        /// Revokes the refresh token and clears the "refreshToken" HttpOnly cookie from the user's browser.
        /// </remarks>
        /// <returns>An empty <see cref="IActionResult"/> indicating successful logout.</returns>
        /// <response code="200">Logged out successfully and refresh token cookie cleared.</response>
        /// <response code="401">User is unauthorized (missing or invalid Bearer access token).</response>
        [Authorize]
        [HttpPost]
        [Route("logout")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Logout()
        {
            string? providedToken = Request.Cookies["refreshToken"];
            if (!string.IsNullOrEmpty(providedToken))
            {
                await _mediator.Send(new LogoutCommand(providedToken));
                Response.Cookies.Delete("refreshToken", new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict
                });
            }

            return Ok();
        }

        /// <summary>
        /// Confirms a user's email address using a verification token and user ID.
        /// </summary>
        /// <remarks>
        /// Sample request:
        ///
        ///     GET /api/v1.0/Auth/confirm-email?userId=3fa85f64-5717-4562-b3fc-2c963f66afa6&amp;token=cfToken123Sample
        ///
        /// </remarks>
        /// <param name="command">Query parameters containing the userId and confirmation token.</param>
        /// <param name="cancellationToken">Cancellation token to observe while executing the request.</param>
        /// <returns>A <see cref="Result"/> indicating success or failure of email confirmation.</returns>
        /// <response code="200">
        /// Email confirmed successfully.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": true
        /// }
        /// </code>
        /// </response>
        /// <response code="400">
        /// Confirmation failed due to an invalid or expired token, or invalid user ID.
        /// 
        /// Sample response:
        /// <code>
        /// {
        ///   "isSuccess": false,
        ///   "error": {
        ///     "code": "Auth.InvalidToken",
        ///     "message": "The email confirmation token is invalid or expired."
        ///   }
        /// }
        /// </code>
        /// </response>
        [HttpGet]
        [Route("confirm-email")]
        [Produces("text/html")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ConfirmEmail([FromQuery] ConfirmEmailCommand command, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(command, cancellationToken);
            if (result.IsFail)
            {
                string errorMessage = string.IsNullOrWhiteSpace(result.Error?.Code)
                    ? "The email confirmation link is invalid or has expired."
                    : result.Error.Code;

                return new ContentResult
                {
                    Content = BuildConfirmEmailHtml(
                        isSuccess: false,
                        title: "Email Confirmation Failed",
                        message: errorMessage),
                    ContentType = "text/html; charset=utf-8",
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }

            return new ContentResult
            {
                Content = BuildConfirmEmailHtml(
                    isSuccess: true,
                    title: "Email Confirmed",
                    message: "Your email address has been verified successfully. You can now return to the ExamGuard app and sign in."),
                ContentType = "text/html; charset=utf-8",
                StatusCode = StatusCodes.Status200OK
            };
        }

        private static string BuildConfirmEmailHtml(bool isSuccess, string title, string message)
        {
            string encodedTitle = WebUtility.HtmlEncode(title);
            string encodedMessage = WebUtility.HtmlEncode(message);

            string accentColor = isSuccess ? "#16a34a" : "#dc2626";
            string iconBg = isSuccess ? "#dcfce7" : "#fee2e2";
            string badgeBg = isSuccess ? "#f0fdf4" : "#fef2f2";
            string badgeText = isSuccess ? "#15803d" : "#b91c1c";
            string badgeLabel = isSuccess ? "Verified" : "Verification Error";

            string iconSvg = isSuccess
                ? @"<svg width=""32"" height=""32"" viewBox=""0 0 24 24"" fill=""none"" stroke=""#16a34a"" stroke-width=""2.5"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true""><path d=""M20 6 9 17l-5-5""/></svg>"
                : @"<svg width=""32"" height=""32"" viewBox=""0 0 24 24"" fill=""none"" stroke=""#dc2626"" stroke-width=""2.5"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true""><circle cx=""12"" cy=""12"" r=""10""/><path d=""m15 9-6 6""/><path d=""m9 9 6 6""/></svg>";

            string helperNote = isSuccess
                ? "You may close this page now."
                : "Please request a new confirmation email from the app or contact your administrator.";

            return $@"<!DOCTYPE html>
                    <html lang=""en"">
                    <head>
                        <meta charset=""UTF-8"">
                        <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
                        <title>{encodedTitle} - ExamGuard</title>
                        <style>
                            * {{ box-sizing: border-box; margin: 0; padding: 0; }}
                            body {{
                                min-height: 100vh;
                                min-height: 100dvh;
                                display: flex;
                                align-items: center;
                                justify-content: center;
                                padding: 20px 16px;
                                background: linear-gradient(135deg, #f1f5f9 0%, #e2e8f0 100%);
                                font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
                                color: #0f172a;
                                -webkit-font-smoothing: antialiased;
                            }}
                            .card {{
                                width: 100%;
                                max-width: 440px;
                                background: #ffffff;
                                border-radius: 16px;
                                overflow: hidden;
                                box-shadow: 0 12px 32px rgba(15, 23, 42, 0.08);
                            }}
                            .header {{
                                background: #1e293b;
                                padding: 20px 24px;
                                text-align: center;
                                border-bottom: 4px solid {accentColor};
                            }}
                            .brand {{
                                font-size: 20px;
                                font-weight: 700;
                                color: #ffffff;
                                letter-spacing: 0.4px;
                            }}
                            .content {{
                                padding: 36px 28px 32px;
                                text-align: center;
                            }}
                            .icon-wrap {{
                                width: 64px;
                                height: 64px;
                                margin: 0 auto 20px;
                                border-radius: 50%;
                                background: {iconBg};
                                display: flex;
                                align-items: center;
                                justify-content: center;
                            }}
                            .badge {{
                                display: inline-block;
                                background: {badgeBg};
                                color: {badgeText};
                                font-size: 12px;
                                font-weight: 700;
                                text-transform: uppercase;
                                letter-spacing: 0.6px;
                                padding: 5px 12px;
                                border-radius: 999px;
                                margin-bottom: 14px;
                            }}
                            h1 {{
                                font-size: 22px;
                                font-weight: 700;
                                color: #0f172a;
                                line-height: 1.3;
                                margin-bottom: 12px;
                            }}
                            p.message {{
                                font-size: 15px;
                                line-height: 1.6;
                                color: #475569;
                                margin-bottom: 24px;
                            }}
                            .divider {{
                                height: 1px;
                                background: #e2e8f0;
                                margin-bottom: 18px;
                            }}
                            p.note {{
                                font-size: 13px;
                                line-height: 1.5;
                                color: #64748b;
                            }}
                            .footer {{
                                background: #f8fafc;
                                padding: 14px 24px;
                                text-align: center;
                                font-size: 12px;
                                color: #94a3b8;
                            }}
                            @media (max-width: 480px) {{
                                .content {{ padding: 28px 20px 24px; }}
                                h1 {{ font-size: 20px; }}
                                p.message {{ font-size: 14px; }}
                            }}
                        </style>
                    </head>
                    <body>
                        <main class=""card"">
                            <header class=""header"">
                                <div class=""brand"">ExamGuard</div>
                            </header>
                            <section class=""content"">
                                <div class=""icon-wrap"">{iconSvg}</div>
                                <div class=""badge"">{badgeLabel}</div>
                                <h1>{encodedTitle}</h1>
                                <p class=""message"">{encodedMessage}</p>
                                <div class=""divider""></div>
                                <p class=""note"">{helperNote}</p>
                            </section>
                            <footer class=""footer"">
                                &copy; ExamGuard Automated Exam Supervision System
                            </footer>
                        </main>
                    </body>
                    </html>";
        }


    }
}
