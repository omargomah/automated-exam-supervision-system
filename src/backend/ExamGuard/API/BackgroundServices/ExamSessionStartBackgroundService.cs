using Application.ExamSessionCommandsAndQueries.Commands.StartDueExamSessions;
using Application.Options;
using MediatR;
using Microsoft.Extensions.Options;

namespace API.BackgroundServices
{
    public sealed class ExamSessionStartBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ExamSessionStartOptions _options;
        private readonly ILogger<ExamSessionStartBackgroundService> _logger;

        public ExamSessionStartBackgroundService(
            IServiceScopeFactory scopeFactory,
            IOptions<ExamSessionStartOptions> options,
            ILogger<ExamSessionStartBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            TimeSpan interval = TimeSpan.FromSeconds(_options.IntervalSeconds);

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
                _logger.LogInformation("ExamSessionStartBackgroundService is stopping gracefully.");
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
                var result = await sender.Send(new StartDueExamSessionsCommand(), stoppingToken);

                if (result.IsFail)
                {
                    _logger.LogError(
                        "StartDueExamSessionsCommand failed: {ErrorCode} - {ErrorMessage}",
                        result.Error!.Code,
                        result.Error.Message);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("ExamSessionStartBackgroundService check canceled due to shutdown.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "An unhandled exception occurred while running the exam session start check.");
            }
        }
    }
}
