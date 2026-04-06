namespace MonitoringDashboard.Application.DTOs;

public class StatsComparisonDto
{
    public required DataPointStatsDto Current { get; init; }
    public DataPointStatsDto? Previous { get; init; }
}
