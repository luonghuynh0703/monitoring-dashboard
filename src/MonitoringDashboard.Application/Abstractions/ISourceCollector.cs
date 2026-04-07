using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Application.DTOs;

namespace MonitoringDashboard.Application.Abstractions;

public interface ISourceCollector
{
    bool CanHandle(DataSource source);
    Task<IReadOnlyList<CollectorResult>> CollectAsync(DataSource source, CancellationToken cancellationToken);
}
