using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IApiLogRepository
{
    Task AddAsync(ApiLog log, CancellationToken cancellationToken);
    Task<IReadOnlyList<ApiLog>> GetByApiIdPagedAsync(
        Guid apiId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<int> CountByApiIdAsync(Guid apiId, CancellationToken cancellationToken);
}
