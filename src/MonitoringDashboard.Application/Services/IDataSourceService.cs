using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public interface IDataSourceService
{
    Task<DataSource> CreateAsync(CreateDataSourceRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<DataSource>> GetAllAsync(CancellationToken cancellationToken);
    Task<DataSource?> ToggleActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken);
    Task<DataSource?> UpdateAsync(Guid id, UpdateDataSourceRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<DataSourceConfigDto?> GetConfigAsync(Guid id, CancellationToken cancellationToken);
    Task<string?> RotateTelemetryApiKeyAsync(Guid id, CancellationToken cancellationToken);
}
