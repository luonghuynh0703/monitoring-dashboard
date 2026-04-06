using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;
using MonitoringDashboard.Api.Hubs;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Api.BackgroundServices;

public class ApiMonitoringBackgroundService : BackgroundService
{
    private const int MaxRetries = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan PollDelay = TimeSpan.FromSeconds(1);
    private readonly ConcurrentDictionary<Guid, DateTime> _lastRunUtc = new();
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _apiLocks = new();
    private readonly ILogger<ApiMonitoringBackgroundService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHubContext<DashboardHub> _hubContext;

    public ApiMonitoringBackgroundService(
        ILogger<ApiMonitoringBackgroundService> logger,
        IServiceScopeFactory scopeFactory,
        IHttpClientFactory httpClientFactory,
        IHubContext<DashboardHub> hubContext)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _httpClientFactory = httpClientFactory;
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
        var apiRepository = scope.ServiceProvider.GetRequiredService<IMonitoredApiRepository>();
        var logRepository = scope.ServiceProvider.GetRequiredService<IApiLogRepository>();

        var apis = await apiRepository.GetActiveAsync(stoppingToken);
        var now = DateTime.UtcNow;
        var activeIds = apis.Select(api => api.Id).ToHashSet();

        foreach (var key in _lastRunUtc.Keys)
        {
            if (!activeIds.Contains(key))
            {
                _lastRunUtc.TryRemove(key, out _);
                _apiLocks.TryRemove(key, out _);
            }
        }

        foreach (var api in apis)
        {
            if (!ShouldRun(api, now))
            {
                continue;
            }

            var apiLock = _apiLocks.GetOrAdd(api.Id, _ => new SemaphoreSlim(1, 1));
            if (!await apiLock.WaitAsync(0, stoppingToken))
            {
                continue;
            }

            try
            {
                _lastRunUtc[api.Id] = now;
                await MonitorApiAsync(api, logRepository, stoppingToken);
            }
            finally
            {
                apiLock.Release();
            }
        }
    }

    private bool ShouldRun(MonitoredApi api, DateTime now)
    {
        if (!_lastRunUtc.TryGetValue(api.Id, out var lastRun))
        {
            return true;
        }

        var intervalSeconds = Math.Max(1, api.IntervalSeconds);
        return now - lastRun >= TimeSpan.FromSeconds(intervalSeconds);
    }

    private async Task MonitorApiAsync(
        MonitoredApi api,
        IApiLogRepository logRepository,
        CancellationToken stoppingToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = RequestResult.Failure(0, "Unknown error", shouldRetry: false);

        try
        {
            result = await ExecuteWithRetriesAsync(api, stoppingToken);
        }
        finally
        {
            stopwatch.Stop();

            if (!stoppingToken.IsCancellationRequested)
            {
                var log = new ApiLog
                {
                    Id = Guid.NewGuid(),
                    MonitoredApiId = api.Id,
                    IsSuccess = result.IsSuccess,
                    StatusCode = result.StatusCode,
                    ResponseTimeMs = stopwatch.ElapsedMilliseconds,
                    ErrorMessage = result.ErrorMessage,
                    CheckedAtUtc = DateTime.UtcNow
                };

                await logRepository.AddAsync(log, stoppingToken);
                await _hubContext.Clients.All.SendAsync(
                    "monitoring:log-created",
                    new
                    {
                        ApiId = api.Id,
                        ApiName = api.Name,
                        Log = ApiLogDto.FromEntity(log)
                    },
                    stoppingToken);

                if (result.IsSuccess)
                {
                    _logger.LogInformation(
                        "Checked {ApiName} with status {StatusCode} in {ElapsedMs} ms.",
                        api.Name,
                        result.StatusCode,
                        log.ResponseTimeMs);
                }
                else
                {
                    _logger.LogWarning(
                        "Check failed for {ApiName}: {ErrorMessage}",
                        api.Name,
                        result.ErrorMessage ?? "Unknown error");
                }
            }
        }
    }

    private async Task<RequestResult> ExecuteWithRetriesAsync(
        MonitoredApi api,
        CancellationToken stoppingToken)
    {
        RequestResult? lastResult = null;

        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            lastResult = await TryRequestAsync(api, stoppingToken);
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

        return lastResult ?? RequestResult.Failure(0, "Unknown error", shouldRetry: false);
    }

    private async Task<RequestResult> TryRequestAsync(
        MonitoredApi api,
        CancellationToken stoppingToken)
    {
        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(api.HttpMethod), api.Url);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            var timeoutSeconds = Math.Max(1, api.TimeoutSeconds);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            var client = _httpClientFactory.CreateClient();
            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);

            var statusCode = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                return RequestResult.Success(statusCode);
            }

            var shouldRetry = statusCode >= 500;
            return RequestResult.Failure(
                statusCode,
                $"Non-success status code: {statusCode}",
                shouldRetry);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            return RequestResult.Failure(0, "Request timed out.", shouldRetry: true);
        }
        catch (Exception ex)
        {
            return RequestResult.Failure(0, ex.Message, shouldRetry: true);
        }
    }

    private sealed class RequestResult
    {
        private RequestResult(bool isSuccess, int statusCode, string? errorMessage, bool shouldRetry)
        {
            IsSuccess = isSuccess;
            StatusCode = statusCode;
            ErrorMessage = errorMessage;
            ShouldRetry = shouldRetry;
        }

        public bool IsSuccess { get; }
        public int StatusCode { get; }
        public string? ErrorMessage { get; }
        public bool ShouldRetry { get; }

        public static RequestResult Success(int statusCode)
        {
            return new RequestResult(true, statusCode, null, shouldRetry: false);
        }

        public static RequestResult Failure(int statusCode, string errorMessage, bool shouldRetry)
        {
            return new RequestResult(false, statusCode, errorMessage, shouldRetry);
        }
    }
}
