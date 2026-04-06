using Microsoft.AspNetCore.SignalR;
using MonitoringDashboard.Api.Hubs;
using MonitoringDashboard.Application.Abstractions;

namespace MonitoringDashboard.Api.BackgroundServices;

public class MonitoringPollingService : BackgroundService
{
    private readonly ILogger<MonitoringPollingService> _logger;
    private readonly IHubContext<DashboardHub> _hubContext;
    private readonly IServiceScopeFactory _scopeFactory;

    public MonitoringPollingService(
        ILogger<MonitoringPollingService> logger,
        IHubContext<DashboardHub> hubContext,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _hubContext = hubContext;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await SendHeartbeatAsync(stoppingToken);

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    protected virtual async Task<int> SendHeartbeatAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IMonitoredApiRepository>();
        var apis = await repository.GetActiveAsync(stoppingToken);

        await _hubContext.Clients.All.SendAsync(
            "monitoring:heartbeat",
            new
            {
                UtcTimestamp = DateTime.UtcNow,
                ActiveApis = apis.Count
            },
            stoppingToken);

        _logger.LogInformation(
            "Monitoring heartbeat sent with {Count} apis.",
            apis.Count);

        return apis.Count;
    }
}
