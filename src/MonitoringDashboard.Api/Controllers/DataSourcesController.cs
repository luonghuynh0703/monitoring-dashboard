using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;

namespace MonitoringDashboard.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/data-sources")]
public class DataSourcesController : ControllerBase
{
    private readonly IDataSourceService _dataSourceService;
    private readonly IDataPointService _dataPointService;

    public DataSourcesController(
        IDataSourceService dataSourceService,
        IDataPointService dataPointService)
    {
        _dataSourceService = dataSourceService;
        _dataPointService = dataPointService;
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<DataSourceDto>> Create(
        [FromBody] CreateDataSourceRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Type.Equals("Website", StringComparison.OrdinalIgnoreCase))
        {
            if (request.WebsiteConfig is null || string.IsNullOrWhiteSpace(request.WebsiteConfig.Url))
            {
                return BadRequest("WebsiteConfig.Url is required.");
            }
        }

        if (request.Type.Equals("Database", StringComparison.OrdinalIgnoreCase))
        {
            if (request.DatabaseConfig is null || string.IsNullOrWhiteSpace(request.DatabaseConfig.ConnectionString))
            {
                return BadRequest("DatabaseConfig.ConnectionString is required.");
            }
        }

        var source = await _dataSourceService.CreateAsync(request, cancellationToken);
        var dto = DataSourceDto.FromEntity(source);
        return Created($"/api/data-sources/{dto.Id}", dto);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DataSourceDto>>> GetAll(CancellationToken cancellationToken)
    {
        var sources = await _dataSourceService.GetAllAsync(cancellationToken);
        var dtos = sources.Select(DataSourceDto.FromEntity).ToList();
        return Ok(dtos);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:guid}/toggle")]
    public async Task<ActionResult<DataSourceDto>> Toggle(
        Guid id,
        [FromBody] ToggleDataSourceRequest request,
        CancellationToken cancellationToken)
    {
        var source = await _dataSourceService.ToggleActiveAsync(id, request.IsActive, cancellationToken);
        if (source is null)
        {
            return NotFound();
        }

        return Ok(DataSourceDto.FromEntity(source));
    }

    [HttpGet("{id:guid}/datapoints")]
    public async Task<ActionResult<IReadOnlyList<DataPointDto>>> GetDataPoints(
        Guid id,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var boundedLimit = Math.Clamp(limit, 1, 200);
        var points = await _dataPointService.GetLatestBySourceAsync(id, boundedLimit, cancellationToken);
        var dtos = points.Select(DataPointDto.FromEntity).ToList();
        return Ok(dtos);
    }

    [HttpGet("{id:guid}/stats")]
    public async Task<ActionResult<StatsComparisonDto>> GetStats(
        Guid id,
        [FromQuery] int minutes = 60,
        [FromQuery] int compareMinutes = 0,
        CancellationToken cancellationToken = default)
    {
        var windowMinutes = Math.Clamp(minutes, 1, 1440);
        var toUtc = DateTime.UtcNow;
        var fromUtc = toUtc.AddMinutes(-windowMinutes);
        var current = await _dataPointService.GetStatsAsync(id, fromUtc, toUtc, cancellationToken);

        DataPointStatsDto? previous = null;
        if (compareMinutes > 0)
        {
            var compareWindow = Math.Clamp(compareMinutes, 1, 1440);
            var previousTo = fromUtc;
            var previousFrom = previousTo.AddMinutes(-compareWindow);
            previous = await _dataPointService.GetStatsAsync(id, previousFrom, previousTo, cancellationToken);
        }

        return Ok(new StatsComparisonDto
        {
            Current = current,
            Previous = previous
        });
    }

    [HttpGet("{id:guid}/export")]
    public async Task<IActionResult> Export(
        Guid id,
        [FromQuery] int minutes = 60,
        CancellationToken cancellationToken = default)
    {
        var windowMinutes = Math.Clamp(minutes, 1, 1440);
        var toUtc = DateTime.UtcNow;
        var fromUtc = toUtc.AddMinutes(-windowMinutes);
        var points = await _dataPointService.GetBySourceRangeAsync(id, fromUtc, toUtc, cancellationToken);

        var lines = new List<string>
        {
            "CollectedAtUtc,IsSuccess,StatusCode,ResponseTimeMs,ErrorMessage"
        };
        foreach (var point in points.OrderBy(p => p.CollectedAtUtc))
        {
            var error = (point.ErrorMessage ?? string.Empty).Replace("\"", "\"\"");
            lines.Add($"{point.CollectedAtUtc:O},{point.IsSuccess},{point.StatusCode},{point.ResponseTimeMs},\"{error}\"");
        }

        var csv = string.Join(Environment.NewLine, lines);
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"datapoints-{id}.csv");
    }
}
