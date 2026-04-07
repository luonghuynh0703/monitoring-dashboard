using System.Diagnostics;
using System.Text.Json;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Infrastructure.Collectors;

public class WebsiteSourceCollector : ISourceCollector
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private readonly IHttpClientFactory _httpClientFactory;

    public WebsiteSourceCollector(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public bool CanHandle(DataSource source)
    {
        return source.Type == DataSourceType.Website;
    }

    public async Task<IReadOnlyList<CollectorResult>> CollectAsync(DataSource source, CancellationToken cancellationToken)
    {
        WebsiteSourceConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<WebsiteSourceConfig>(source.ConfigJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            return new List<CollectorResult>
            {
                CollectorResult.Failure(0, 0, $"Invalid config: {ex.Message}", shouldRetry: false)
            };
        }

        if (config is null || string.IsNullOrWhiteSpace(config.Url))
        {
            return new List<CollectorResult>
            {
                CollectorResult.Failure(0, 0, "Missing URL in config.", shouldRetry: false)
            };
        }

        var methods = NormalizeMethods(config);
        var results = new List<CollectorResult>();

        foreach (var method in methods)
        {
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
                    results.Add(CollectorResult.Success(statusCode, stopwatch.ElapsedMilliseconds, method, config.Url));
                    continue;
                }

                var shouldRetry = statusCode >= 500;
                results.Add(CollectorResult.Failure(
                    statusCode,
                    stopwatch.ElapsedMilliseconds,
                    $"Non-success status code: {statusCode}",
                    shouldRetry,
                    method,
                    config.Url));
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                stopwatch.Stop();
                results.Add(CollectorResult.Failure(0, stopwatch.ElapsedMilliseconds, "Request timed out.", shouldRetry: true, method, config.Url));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                results.Add(CollectorResult.Failure(0, stopwatch.ElapsedMilliseconds, ex.Message, shouldRetry: true, method, config.Url));
            }
        }

        return results;
    }

    private static List<string> NormalizeMethods(WebsiteSourceConfig config)
    {
        var methods = config.Methods?
            .Where(method => !string.IsNullOrWhiteSpace(method))
            .Select(method => method.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()
            ?? new List<string>();

        if (methods.Count == 0)
        {
            var fallback = string.IsNullOrWhiteSpace(config.Method) ? "GET" : config.Method.Trim().ToUpperInvariant();
            methods.Add(fallback);
        }

        return methods;
    }
}
