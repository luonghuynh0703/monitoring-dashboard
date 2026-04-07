using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public class AlertRuleService : IAlertRuleService
{
    private readonly IAlertRuleRepository _repository;

    public AlertRuleService(IAlertRuleRepository repository)
    {
        _repository = repository;
    }

    public async Task<AlertRule> CreateAsync(CreateAlertRuleRequest request, CancellationToken cancellationToken)
    {
        var rule = new AlertRule
        {
            Id = Guid.NewGuid(),
            DataSourceId = request.DataSourceId,
            Name = request.Name.Trim(),
            FailureRateThresholdPercent = request.FailureRateThresholdPercent,
            LatencyThresholdMs = request.LatencyThresholdMs,
            EvaluationWindowMinutes = request.EvaluationWindowMinutes,
            IsActive = request.IsActive,
            WebhookUrl = string.IsNullOrWhiteSpace(request.WebhookUrl) ? null : request.WebhookUrl.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        await _repository.AddAsync(rule, cancellationToken);
        return rule;
    }

    public Task<IReadOnlyList<AlertRule>> GetAllAsync(CancellationToken cancellationToken)
    {
        return _repository.GetAllAsync(cancellationToken);
    }

    public async Task<AlertRule?> ToggleAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var rule = await _repository.GetByIdAsync(id, cancellationToken);
        if (rule is null)
        {
            return null;
        }

        if (rule.IsActive != isActive)
        {
            rule.IsActive = isActive;
            await _repository.UpdateAsync(rule, cancellationToken);
        }

        return rule;
    }

    public async Task<AlertRule?> UpdateAsync(Guid id, UpdateAlertRuleRequest request, CancellationToken cancellationToken)
    {
        var rule = await _repository.GetByIdAsync(id, cancellationToken);
        if (rule is null)
        {
            return null;
        }

        rule.Name = request.Name.Trim();
        rule.FailureRateThresholdPercent = request.FailureRateThresholdPercent;
        rule.LatencyThresholdMs = request.LatencyThresholdMs;
        rule.EvaluationWindowMinutes = request.EvaluationWindowMinutes;
        rule.IsActive = request.IsActive;
        rule.WebhookUrl = string.IsNullOrWhiteSpace(request.WebhookUrl) ? null : request.WebhookUrl.Trim();

        await _repository.UpdateAsync(rule, cancellationToken);
        return rule;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var rule = await _repository.GetByIdAsync(id, cancellationToken);
        if (rule is null)
        {
            return false;
        }

        await _repository.DeleteAsync(rule, cancellationToken);
        return true;
    }
}
