using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IDataSourceRepository
{
    Task<IReadOnlyList<DataSource>> GetActiveAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<DataSource>> GetAllAsync(CancellationToken cancellationToken);
    Task<DataSource?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<DataSource?> GetByTelemetryApiKeyAsync(string apiKey, CancellationToken cancellationToken);
    Task AddAsync(DataSource source, CancellationToken cancellationToken);
    Task UpdateAsync(DataSource source, CancellationToken cancellationToken);
    Task DeleteAsync(DataSource source, CancellationToken cancellationToken);
}
