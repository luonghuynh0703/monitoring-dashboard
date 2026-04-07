using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MonitoringDashboard.Api.Hubs;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;

namespace MonitoringDashboard.Api.Controllers;

[ApiController]
[Route("api/telemetry")]
public class TelemetryController : ControllerBase
{
    private const string ApiKeyHeader = "X-Api-Key";
    private const int MaxRequestsPerMinute = 300;
    private static readonly ConcurrentDictionary<string, RateWindow> RateLimits = new();
    private readonly ITelemetryIngestService _ingestService;
    private readonly IHubContext<DashboardHub> _hubContext;

    public TelemetryController(
        ITelemetryIngestService ingestService,
        IHubContext<DashboardHub> hubContext)
    {
        _ingestService = ingestService;
        _hubContext = hubContext;
    }

    [AllowAnonymous]
    [HttpPost("requests")]
    public async Task<ActionResult<DataPointDto>> Ingest(
        [FromBody] TelemetryIngestRequest request,
        CancellationToken cancellationToken)
    {
        if (!Request.Headers.TryGetValue(ApiKeyHeader, out var apiKeyValues) ||
            string.IsNullOrWhiteSpace(apiKeyValues.FirstOrDefault()))
        {
            return Unauthorized("Missing API key.");
        }

        var apiKey = apiKeyValues.First()!.Trim();
        if (!TryConsume(apiKey, out var retryAfterSeconds))
        {
            Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
            return StatusCode(429, "Rate limit exceeded.");
        }

        var result = await _ingestService.IngestAsync(apiKey, request, cancellationToken);
        if (result is null)
        {
            return Unauthorized("Invalid API key or inactive source.");
        }

        var dto = DataPointDto.FromEntity(result.DataPoint);
        await _hubContext.Clients.All.SendAsync(
            "monitoring:datapoint-created",
            new
            {
                SourceId = result.Source.Id,
                SourceName = result.Source.Name,
                SourceType = result.Source.Type.ToString(),
                DataPoint = dto
            },
            cancellationToken);

        return Ok(dto);
    }

    private static bool TryConsume(string apiKey, out int retryAfterSeconds)
    {
        var now = DateTime.UtcNow;
        var window = RateLimits.GetOrAdd(apiKey, _ => new RateWindow(now));

        lock (window)
        {
            if ((now - window.WindowStartUtc) > TimeSpan.FromMinutes(1))
            {
                window.WindowStartUtc = now;
                window.Count = 0;
            }

            if (window.Count >= MaxRequestsPerMinute)
            {
                var resetAt = window.WindowStartUtc.AddMinutes(1);
                retryAfterSeconds = Math.Max(1, (int)Math.Ceiling((resetAt - now).TotalSeconds));
                return false;
            }

            window.Count++;
            retryAfterSeconds = 0;
            return true;
        }
    }

    private sealed class RateWindow
    {
        public RateWindow(DateTime windowStartUtc)
        {
            WindowStartUtc = windowStartUtc;
        }

        public DateTime WindowStartUtc { get; set; }
        public int Count { get; set; }
    }
}
