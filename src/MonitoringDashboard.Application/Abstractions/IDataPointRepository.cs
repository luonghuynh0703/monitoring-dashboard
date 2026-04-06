using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IDataPointRepository
{
    Task AddAsync(DataPoint point, CancellationToken cancellationToken);
    Task<IReadOnlyList<DataPoint>> GetLatestBySourceAsync(
        Guid dataSourceId,
        int limit,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<DataPoint>> GetBySourceRangeAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken);
}
