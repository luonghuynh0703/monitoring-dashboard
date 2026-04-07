using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public interface IAlertRuleService
{
    Task<AlertRule> CreateAsync(CreateAlertRuleRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<AlertRule>> GetAllAsync(CancellationToken cancellationToken);
    Task<AlertRule?> ToggleAsync(Guid id, bool isActive, CancellationToken cancellationToken);
    Task<AlertRule?> UpdateAsync(Guid id, UpdateAlertRuleRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
