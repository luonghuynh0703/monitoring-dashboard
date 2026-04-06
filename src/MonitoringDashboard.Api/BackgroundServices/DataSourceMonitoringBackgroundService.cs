using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using MonitoringDashboard.Api.Hubs;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Api.BackgroundServices;

public class DataSourceMonitoringBackgroundService : BackgroundService
{
    private const int MaxRetries = 3;
    private const int MaxConsecutiveFailures = 5;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan PollDelay = TimeSpan.FromSeconds(1);
    private readonly ConcurrentDictionary<Guid, DateTime> _lastRunUtc = new();
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _locks = new();
    private readonly ConcurrentDictionary<Guid, int> _failureCounts = new();
    private readonly ILogger<DataSourceMonitoringBackgroundService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IReadOnlyList<ISourceCollector> _collectors;
    private readonly IHubContext<DashboardHub> _hubContext;

    public DataSourceMonitoringBackgroundService(
        ILogger<DataSourceMonitoringBackgroundService> logger,
        IServiceScopeFactory scopeFactory,
        IEnumerable<ISourceCollector> collectors,
        IHubContext<DashboardHub> hubContext)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _collectors = collectors.ToList();
        _hubContext = hubContext;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync(stoppingToken);
            await Task.Delay(PollDelay, stoppingToken);
        }
    }

    protected virtual async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var sourceRepository = scope.ServiceProvider.GetRequiredService<IDataSourceRepository>();
        var pointRepository = scope.ServiceProvider.GetRequiredService<IDataPointRepository>();
        var alertEvaluation = scope.ServiceProvider.GetRequiredService<IAlertEvaluationService>();

        var sources = await sourceRepository.GetActiveAsync(stoppingToken);
        var now = DateTime.UtcNow;
        var activeIds = sources.Select(source => source.Id).ToHashSet();

        foreach (var key in _lastRunUtc.Keys)
        {
            if (!activeIds.Contains(key))
            {
                _lastRunUtc.TryRemove(key, out _);
                _locks.TryRemove(key, out _);
                _failureCounts.TryRemove(key, out _);
            }
        }

        foreach (var source in sources)
        {
            if (!ShouldRun(source, now))
            {
                continue;
            }

            var sourceLock = _locks.GetOrAdd(source.Id, _ => new SemaphoreSlim(1, 1));
            if (!await sourceLock.WaitAsync(0, stoppingToken))
            {
                continue;
            }

            try
            {
                _lastRunUtc[source.Id] = now;
                await CollectAndPersistAsync(
                    source,
                    sourceRepository,
                    pointRepository,
                    alertEvaluation,
                    stoppingToken);
            }
            finally
            {
                sourceLock.Release();
            }
        }
    }

    private bool ShouldRun(DataSource source, DateTime now)
    {
        if (!_lastRunUtc.TryGetValue(source.Id, out var lastRun))
        {
            return true;
        }

        var intervalSeconds = Math.Max(1, source.IntervalSeconds);
        return now - lastRun >= TimeSpan.FromSeconds(intervalSeconds);
    }

    private async Task CollectAndPersistAsync(
        DataSource source,
        IDataSourceRepository sourceRepository,
        IDataPointRepository pointRepository,
        IAlertEvaluationService alertEvaluation,
        CancellationToken stoppingToken)
    {
        var collector = _collectors.FirstOrDefault(c => c.CanHandle(source));
        if (collector is null)
        {
            _logger.LogWarning("No collector found for source {SourceId}.", source.Id);
            return;
        }

        var result = await CollectWithRetriesAsync(collector, source, stoppingToken);
        var dataPoint = new DataPoint
        {
            Id = Guid.NewGuid(),
            DataSourceId = source.Id,
            IsSuccess = result.IsSuccess,
            StatusCode = result.StatusCode,
            ResponseTimeMs = result.ResponseTimeMs,
            ErrorMessage = result.ErrorMessage,
            CollectedAtUtc = DateTime.UtcNow
        };

        await pointRepository.AddAsync(dataPoint, stoppingToken);
        await alertEvaluation.EvaluateAsync(source, stoppingToken);

        if (result.IsSuccess)
        {
            _failureCounts.AddOrUpdate(source.Id, 0, (_, __) => 0);
        }
        else
        {
            var failures = _failureCounts.AddOrUpdate(source.Id, 1, (_, current) => current + 1);
            if (failures >= MaxConsecutiveFailures)
            {
                source.IsActive = false;
                await sourceRepository.UpdateAsync(source, stoppingToken);
                _failureCounts[source.Id] = 0;
                _logger.LogWarning("Source {SourceName} auto-disabled after failures.", source.Name);
            }
        }

        await _hubContext.Clients.All.SendAsync(
            "monitoring:datapoint-created",
            new
            {
                SourceId = source.Id,
                SourceName = source.Name,
                SourceType = source.Type.ToString(),
                DataPoint = DataPointDto.FromEntity(dataPoint)
            },
            stoppingToken);
    }

    private async Task<CollectorResult> CollectWithRetriesAsync(
        ISourceCollector collector,
        DataSource source,
        CancellationToken stoppingToken)
    {
        CollectorResult? lastResult = null;

        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            lastResult = await collector.CollectAsync(source, stoppingToken);
            if (lastResult.IsSuccess)
            {
                return lastResult;
            }

            if (!lastResult.ShouldRetry || attempt == MaxRetries)
            {
                return lastResult;
            }

            await Task.Delay(RetryDelay, stoppingToken);
        }

        return lastResult ?? CollectorResult.Failure(0, 0, "Unknown error", shouldRetry: false);
    }
}
