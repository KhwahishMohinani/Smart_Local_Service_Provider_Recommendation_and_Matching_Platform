using SmartService.Application.Bookings;
using SmartService.Application.Matching;

namespace SmartService.API.BackgroundJobs;

public sealed class MatchingBackgroundService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MatchingBackgroundService> _logger;

    public MatchingBackgroundService(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<MatchingBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, _timeProvider);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var matchingService = scope.ServiceProvider.GetRequiredService<IMatchingService>();
                await matchingService.ProcessDueWorkAsync(stoppingToken);
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                await bookingService.ExpireMissedStartsAsync(stoppingToken);
                await bookingService.IssueDueStartOtpsAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "Matching background run failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
