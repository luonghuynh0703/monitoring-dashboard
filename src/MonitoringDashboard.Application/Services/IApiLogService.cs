using MonitoringDashboard.Application.DTOs;

namespace MonitoringDashboard.Application.Services;

public interface IApiLogService
{
    Task<PagedResult<ApiLogDto>> GetByApiIdAsync(
        Guid apiId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
