namespace MonitoringDashboard.Application.DTOs;

public class TelemetrySourceConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string? Environment { get; set; }
}
