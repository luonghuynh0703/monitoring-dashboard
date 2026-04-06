namespace MonitoringDashboard.Domain.Entities;

public class AlertRule
{
    public Guid Id { get; set; }
    public Guid DataSourceId { get; set; }
    public DataSource? DataSource { get; set; }
    public string Name { get; set; } = string.Empty;
    public int FailureRateThresholdPercent { get; set; } = 50;
    public int LatencyThresholdMs { get; set; } = 1000;
    public int EvaluationWindowMinutes { get; set; } = 10;
    public bool IsActive { get; set; } = true;
    public string? WebhookUrl { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<AlertEvent> Events { get; set; } = new List<AlertEvent>();
}
