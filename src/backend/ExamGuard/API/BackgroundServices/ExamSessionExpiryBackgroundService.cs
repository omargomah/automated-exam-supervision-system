using Application.ExamSessionCommandsAndQueries.Commands.CompleteExpiredExamSessions;
using Application.Options;
using MediatR;
using Microsoft.Extensions.Options;

namespace API.BackgroundServices
{
    public sealed class ExamSessionExpiryBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ExamSessionExpiryOptions _options;
        private readonly ILogger<ExamSessionExpiryBackgroundService> _logger;

        public ExamSessionExpiryBackgroundService(
            IServiceScopeFactory scopeFactory,
            IOptions<ExamSessionExpiryOptions> options,
            ILogger<ExamSessionExpiryBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            TimeSpan interval = TimeSpan.FromMinutes(_options.IntervalMinutes);
            _logger.LogInformation(
                "ExamSessionExpiryBackgroundService started with interval {IntervalMinutes} minute(s).",
                _options.IntervalMinutes);

            // Run once immediately on startup
            await RunCheckSafelyAsync(stoppingToken);

            using var timer = new PeriodicTimer(interval);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await RunCheckSafelyAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("ExamSessionExpiryBackgroundService is stopping gracefully.");
            }
        }

        private async Task RunCheckSafelyAsync(CancellationToken stoppingToken)
        {
            if (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                var result = await sender.Send(new CompleteExpiredExamSessionsCommand(), stoppingToken);

                if (result.IsFail)
                {
                    _logger.LogWarning(
                        "CompleteExpiredExamSessionsCommand failed: {ErrorCode} - {ErrorMessage}",
                        result.Error!.Code,
                        result.Error.Message);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "An unhandled exception occurred while running the exam session expiry check.");
            }
        }
    }
}
