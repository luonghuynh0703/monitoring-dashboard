using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class CreateAlertRuleRequest
{
    [Required]
    public Guid DataSourceId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 100)]
    public int FailureRateThresholdPercent { get; set; } = 50;

    [Range(1, 120000)]
    public int LatencyThresholdMs { get; set; } = 1000;

    [Range(1, 1440)]
    public int EvaluationWindowMinutes { get; set; } = 10;

    public bool IsActive { get; set; } = true;

    [StringLength(2000)]
    public string? WebhookUrl { get; set; }
}
