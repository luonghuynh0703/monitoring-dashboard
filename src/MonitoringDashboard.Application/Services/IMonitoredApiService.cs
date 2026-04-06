using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Application.DTOs;

namespace MonitoringDashboard.Application.Services;

public interface IMonitoredApiService
{
    Task<MonitoredApi> CreateAsync(CreateMonitoredApiRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<MonitoredApi>> GetAllAsync(CancellationToken cancellationToken);
    Task<MonitoredApi?> ToggleActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken);
}
