using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.DTOs;

public class TelemetryIngestResult
{
    public TelemetryIngestResult(DataSource source, DataPoint dataPoint)
    {
        Source = source;
        DataPoint = dataPoint;
    }

    public DataSource Source { get; }
    public DataPoint DataPoint { get; }
}
