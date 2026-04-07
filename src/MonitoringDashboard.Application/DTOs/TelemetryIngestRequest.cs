using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class TelemetryIngestRequest
{
    [Required]
    [StringLength(2000)]
    public string Endpoint { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string Method { get; set; } = "GET";

    [Range(0, 599)]
    public int StatusCode { get; set; }

    [Range(0, 600000)]
    public long DurationMs { get; set; }

    [StringLength(2000)]
    public string? ErrorMessage { get; set; }

    public DateTime? TimestampUtc { get; set; }
}
