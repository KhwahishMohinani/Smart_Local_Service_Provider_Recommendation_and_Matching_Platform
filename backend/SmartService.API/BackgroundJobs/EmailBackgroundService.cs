using SmartService.Application.Notifications;

namespace SmartService.API.BackgroundJobs;

public sealed class EmailBackgroundService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EmailSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EmailBackgroundService> _logger;

    public EmailBackgroundService(
        IServiceScopeFactory scopeFactory,
        EmailSettings settings,
        TimeProvider timeProvider,
        ILogger<EmailBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled)
        {
            _logger.LogInformation("Email sending is turned off. Set Smtp__Enabled=true to turn it on.");
            return;
        }

        using var timer = new PeriodicTimer(Interval, _timeProvider);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<IEmailDispatcher>();
                await dispatcher.DispatchDueAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "Email background run failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
