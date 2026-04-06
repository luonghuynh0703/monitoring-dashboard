using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class CreateMonitoredApiRequest
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Url]
    [StringLength(2000)]
    public string Url { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    [RegularExpression("(?i)^(GET|POST|PUT|PATCH|DELETE|HEAD|OPTIONS)$")]
    public string HttpMethod { get; set; } = "GET";

    [Range(5, 86400)]
    public int IntervalSeconds { get; set; } = 60;

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 10;

    public bool IsActive { get; set; } = true;
}
