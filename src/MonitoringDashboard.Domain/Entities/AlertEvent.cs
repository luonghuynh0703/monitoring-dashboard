namespace MonitoringDashboard.Domain.Entities;

public class AlertEvent
{
    public Guid Id { get; set; }
    public Guid AlertRuleId { get; set; }
    public AlertRule? AlertRule { get; set; }
    public Guid DataSourceId { get; set; }
    public DataSource? DataSource { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime TriggeredAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsAcknowledged { get; set; }
}
