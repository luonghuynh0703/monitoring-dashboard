using System.Diagnostics;
using System.Text.Json;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Infrastructure.Collectors;

public class WebsiteSourceCollector : ISourceCollector
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
    private readonly IHttpClientFactory _httpClientFactory;

    public WebsiteSourceCollector(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public bool CanHandle(DataSource source)
    {
        return source.Type == DataSourceType.Website;
    }

    public async Task<CollectorResult> CollectAsync(DataSource source, CancellationToken cancellationToken)
    {
        WebsiteSourceConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<WebsiteSourceConfig>(source.ConfigJson);
        }
        catch (JsonException ex)
        {
            return CollectorResult.Failure(0, 0, $"Invalid config: {ex.Message}", shouldRetry: false);
        }

        if (config is null || string.IsNullOrWhiteSpace(config.Url))
        {
            return CollectorResult.Failure(0, 0, "Missing URL in config.", shouldRetry: false);
        }

        var method = string.IsNullOrWhiteSpace(config.Method) ? "GET" : config.Method.Trim().ToUpperInvariant();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), config.Url);
            if (config.Headers is not null)
            {
                foreach (var header in config.Headers)
                {
                    request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(DefaultTimeout);

            var client = _httpClientFactory.CreateClient();
            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);

            stopwatch.Stop();

            var statusCode = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                return CollectorResult.Success(statusCode, stopwatch.ElapsedMilliseconds);
            }

            var shouldRetry = statusCode >= 500;
            return CollectorResult.Failure(
                statusCode,
                stopwatch.ElapsedMilliseconds,
                $"Non-success status code: {statusCode}",
                shouldRetry);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            return CollectorResult.Failure(0, stopwatch.ElapsedMilliseconds, "Request timed out.", shouldRetry: true);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return CollectorResult.Failure(0, stopwatch.ElapsedMilliseconds, ex.Message, shouldRetry: true);
        }
    }
}
