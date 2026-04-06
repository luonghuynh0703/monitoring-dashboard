using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.DTOs;

public class AlertEventDto
{
    public Guid Id { get; set; }
    public Guid DataSourceId { get; set; }
    public Guid AlertRuleId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime TriggeredAtUtc { get; set; }
    public bool IsAcknowledged { get; set; }

    public static AlertEventDto FromEntity(AlertEvent alertEvent)
    {
        return new AlertEventDto
        {
            Id = alertEvent.Id,
            DataSourceId = alertEvent.DataSourceId,
            AlertRuleId = alertEvent.AlertRuleId,
            Message = alertEvent.Message,
            TriggeredAtUtc = alertEvent.TriggeredAtUtc,
            IsAcknowledged = alertEvent.IsAcknowledged
        };
    }
}
