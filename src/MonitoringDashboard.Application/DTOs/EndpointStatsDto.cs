namespace MonitoringDashboard.Application.DTOs;

public class EndpointStatsDto
{
    public string Endpoint { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public double ErrorRatePercent { get; set; }
    public double AverageLatencyMs { get; set; }
    public long P95LatencyMs { get; set; }
    public long P99LatencyMs { get; set; }
}
