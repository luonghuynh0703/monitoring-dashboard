using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.DTOs;

public class AlertRuleDto
{
    public Guid Id { get; set; }
    public Guid DataSourceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int FailureRateThresholdPercent { get; set; }
    public int LatencyThresholdMs { get; set; }
    public int EvaluationWindowMinutes { get; set; }
    public bool IsActive { get; set; }
    public string? WebhookUrl { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public static AlertRuleDto FromEntity(AlertRule rule)
    {
        return new AlertRuleDto
        {
            Id = rule.Id,
            DataSourceId = rule.DataSourceId,
            Name = rule.Name,
            FailureRateThresholdPercent = rule.FailureRateThresholdPercent,
            LatencyThresholdMs = rule.LatencyThresholdMs,
            EvaluationWindowMinutes = rule.EvaluationWindowMinutes,
            IsActive = rule.IsActive,
            WebhookUrl = rule.WebhookUrl,
            CreatedAtUtc = rule.CreatedAtUtc
        };
    }
}
