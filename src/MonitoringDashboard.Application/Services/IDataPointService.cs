using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public interface IDataPointService
{
    Task<IReadOnlyList<DataPoint>> GetLatestBySourceAsync(
        Guid dataSourceId,
        int limit,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<DataPoint>> GetBySourceRangeAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken);
    Task<DataPointStatsDto> GetStatsAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<EndpointStatsDto>> GetStatsByEndpointAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken);
}
