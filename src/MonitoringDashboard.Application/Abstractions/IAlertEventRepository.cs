using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IAlertEventRepository
{
    Task AddAsync(AlertEvent alertEvent, CancellationToken cancellationToken);
    Task<IReadOnlyList<AlertEvent>> GetLatestAsync(int limit, CancellationToken cancellationToken);
    Task<AlertEvent?> GetLatestForRuleAsync(Guid alertRuleId, CancellationToken cancellationToken);
    Task<AlertEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task UpdateAsync(AlertEvent alertEvent, CancellationToken cancellationToken);
}
