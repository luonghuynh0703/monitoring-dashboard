using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;

namespace MonitoringDashboard.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/monitored-apis")]
public class MonitoredApisController : ControllerBase
{
    private readonly IMonitoredApiService _service;
    private readonly IApiLogService _logService;

    public MonitoredApisController(IMonitoredApiService service, IApiLogService logService)
    {
        _service = service;
        _logService = logService;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MonitoredApiDto>> Create(
        [FromBody] CreateMonitoredApiRequest request,
        CancellationToken cancellationToken)
    {
        var api = await _service.CreateAsync(request, cancellationToken);
        var dto = MonitoredApiDto.FromEntity(api);

        return Created($"/api/monitored-apis/{dto.Id}", dto);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MonitoredApiDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var apis = await _service.GetAllAsync(cancellationToken);
        var dtos = apis.Select(MonitoredApiDto.FromEntity).ToList();

        return Ok(dtos);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:guid}/toggle")]
    public async Task<ActionResult<MonitoredApiDto>> ToggleActive(
        Guid id,
        [FromBody] ToggleMonitoredApiRequest request,
        CancellationToken cancellationToken)
    {
        var api = await _service.ToggleActiveAsync(id, request.IsActive, cancellationToken);
        if (api is null)
        {
            return NotFound();
        }

        return Ok(MonitoredApiDto.FromEntity(api));
    }

    [HttpGet("{id:guid}/logs")]
    public async Task<ActionResult<PagedResult<ApiLogDto>>> GetLogs(
        Guid id,
        [FromQuery] ApiLogQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _logService.GetByApiIdAsync(
            id,
            query.Page,
            query.PageSize,
            cancellationToken);

        return Ok(result);
    }
}
