using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;

namespace MonitoringDashboard.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/alert-events")]
public class AlertEventsController : ControllerBase
{
    private readonly IAlertEventService _eventService;

    public AlertEventsController(IAlertEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AlertEventDto>>> GetLatest(
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var boundedLimit = Math.Clamp(limit, 1, 200);
        var events = await _eventService.GetLatestAsync(boundedLimit, cancellationToken);
        var dtos = events.Select(AlertEventDto.FromEntity).ToList();
        return Ok(dtos);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:guid}/ack")]
    public async Task<ActionResult<AlertEventDto>> Acknowledge(
        Guid id,
        [FromBody] AcknowledgeAlertEventRequest request,
        CancellationToken cancellationToken = default)
    {
        var alertEvent = await _eventService.AcknowledgeAsync(id, request.IsAcknowledged, cancellationToken);
        if (alertEvent is null)
        {
            return NotFound();
        }

        return Ok(AlertEventDto.FromEntity(alertEvent));
    }
}
