using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public interface IAlertEventService
{
    Task<IReadOnlyList<AlertEvent>> GetLatestAsync(int limit, CancellationToken cancellationToken);
    Task<AlertEvent?> AcknowledgeAsync(Guid id, bool isAcknowledged, CancellationToken cancellationToken);
}
