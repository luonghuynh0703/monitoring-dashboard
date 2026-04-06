using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IMonitoredApiRepository
{
    Task<IReadOnlyList<MonitoredApi>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<MonitoredApi>> GetActiveAsync(CancellationToken cancellationToken);
    Task<MonitoredApi?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(MonitoredApi api, CancellationToken cancellationToken);
    Task UpdateAsync(MonitoredApi api, CancellationToken cancellationToken);
}
