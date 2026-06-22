using FIFA.Api.Services;

namespace FIFA.Api.BackgroundJobs;

public class MatchSyncService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MatchSyncService> _logger;
    private readonly TimeSpan _syncInterval = TimeSpan.FromMinutes(30);

    public MatchSyncService(IServiceProvider serviceProvider, ILogger<MatchSyncService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Match Sync Background Service is starting.");

        // 1. Initial seed & sync on startup
        try
        {
            await ExecuteSyncAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during initial database seed and sync on startup");
        }

        // 2. Poll loop
        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Match Sync Background Service is sleeping for {Interval} minutes.", _syncInterval.TotalMinutes);
            try
            {
                await Task.Delay(_syncInterval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            _logger.LogInformation("Match Sync Background Service is starting periodic sync.");
            try
            {
                await ExecuteSyncAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during periodic match sync");
            }
        }

        _logger.LogInformation("Match Sync Background Service is stopping.");
    }

    private async Task ExecuteSyncAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var matchService = scope.ServiceProvider.GetRequiredService<IMatchService>();

        _logger.LogInformation("Executing database seeding...");
        await matchService.SeedCategoriesAsync();

        _logger.LogInformation("Executing teams sync...");
        await matchService.SyncTeamsAsync();

        _logger.LogInformation("Executing matches sync...");
        await matchService.SyncMatchesAndScoreAsync();
    }
}
