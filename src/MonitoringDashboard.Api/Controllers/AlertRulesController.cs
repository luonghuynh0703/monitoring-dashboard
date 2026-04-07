using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;

namespace MonitoringDashboard.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/alert-rules")]
public class AlertRulesController : ControllerBase
{
    private readonly IAlertRuleService _ruleService;

    public AlertRulesController(IAlertRuleService ruleService)
    {
        _ruleService = ruleService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AlertRuleDto>>> GetAll(CancellationToken cancellationToken)
    {
        var rules = await _ruleService.GetAllAsync(cancellationToken);
        var dtos = rules.Select(AlertRuleDto.FromEntity).ToList();
        return Ok(dtos);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<AlertRuleDto>> Create(
        [FromBody] CreateAlertRuleRequest request,
        CancellationToken cancellationToken)
    {
        var rule = await _ruleService.CreateAsync(request, cancellationToken);
        var dto = AlertRuleDto.FromEntity(rule);
        return Created($"/api/alert-rules/{dto.Id}", dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:guid}/toggle")]
    public async Task<ActionResult<AlertRuleDto>> Toggle(
        Guid id,
        [FromBody] ToggleAlertRuleRequest request,
        CancellationToken cancellationToken)
    {
        var rule = await _ruleService.ToggleAsync(id, request.IsActive, cancellationToken);
        if (rule is null)
        {
            return NotFound();
        }

        return Ok(AlertRuleDto.FromEntity(rule));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AlertRuleDto>> Update(
        Guid id,
        [FromBody] UpdateAlertRuleRequest request,
        CancellationToken cancellationToken)
    {
        var rule = await _ruleService.UpdateAsync(id, request, cancellationToken);
        if (rule is null)
        {
            return NotFound();
        }

        return Ok(AlertRuleDto.FromEntity(rule));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _ruleService.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
