using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class UpdateDataSourceRequest
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [RegularExpression("(?i)^(Website|Database|Telemetry)$")]
    public string Type { get; set; } = "Website";

    [Range(5, 86400)]
    public int IntervalSeconds { get; set; } = 60;

    public bool IsActive { get; set; } = true;

    public WebsiteSourceConfig? WebsiteConfig { get; set; }
    public DatabaseSourceConfig? DatabaseConfig { get; set; }
    public TelemetrySourceConfig? TelemetryConfig { get; set; }
}
