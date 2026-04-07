namespace MonitoringDashboard.Application.DTOs;

public class DataSourceConfigDto
{
    public string Type { get; set; } = string.Empty;
    public WebsiteSourceConfig? WebsiteConfig { get; set; }
    public DatabaseSourceConfig? DatabaseConfig { get; set; }
    public TelemetrySourceConfig? TelemetryConfig { get; set; }
    public string RawConfigJson { get; set; } = "{}";
}
