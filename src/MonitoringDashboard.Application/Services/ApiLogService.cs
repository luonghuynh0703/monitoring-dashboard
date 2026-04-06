using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;

namespace MonitoringDashboard.Application.Services;

public class ApiLogService : IApiLogService
{
    private readonly IApiLogRepository _repository;

    public ApiLogService(IApiLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<ApiLogDto>> GetByApiIdAsync(
        Guid apiId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var total = await _repository.CountByApiIdAsync(apiId, cancellationToken);
        var logs = await _repository.GetByApiIdPagedAsync(apiId, page, pageSize, cancellationToken);
        var items = logs.Select(ApiLogDto.FromEntity).ToList();

        return new PagedResult<ApiLogDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }
}
