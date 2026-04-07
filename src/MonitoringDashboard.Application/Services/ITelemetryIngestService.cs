using MonitoringDashboard.Application.DTOs;

namespace MonitoringDashboard.Application.Services;

public interface ITelemetryIngestService
{
    Task<TelemetryIngestResult?> IngestAsync(
        string apiKey,
        TelemetryIngestRequest request,
        CancellationToken cancellationToken);
}
