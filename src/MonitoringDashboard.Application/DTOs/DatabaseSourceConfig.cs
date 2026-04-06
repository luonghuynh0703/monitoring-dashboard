namespace MonitoringDashboard.Application.DTOs;

public class DatabaseSourceConfig
{
    public string Provider { get; set; } = "SqlServer";
    public string ConnectionString { get; set; } = string.Empty;
    public string Query { get; set; } = "SELECT 1";
}
