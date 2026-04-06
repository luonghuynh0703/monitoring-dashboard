using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public interface IDataSourceService
{
    Task<DataSource> CreateAsync(CreateDataSourceRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<DataSource>> GetAllAsync(CancellationToken cancellationToken);
    Task<DataSource?> ToggleActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken);
}
