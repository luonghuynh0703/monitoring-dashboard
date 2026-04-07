using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IAlertRuleRepository
{
    Task<IReadOnlyList<AlertRule>> GetActiveBySourceAsync(Guid dataSourceId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AlertRule>> GetAllAsync(CancellationToken cancellationToken);
    Task<AlertRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(AlertRule rule, CancellationToken cancellationToken);
    Task UpdateAsync(AlertRule rule, CancellationToken cancellationToken);
    Task DeleteAsync(AlertRule rule, CancellationToken cancellationToken);
}
