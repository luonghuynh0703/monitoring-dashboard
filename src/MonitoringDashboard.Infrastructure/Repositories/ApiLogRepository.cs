using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Infrastructure.Repositories;

public class ApiLogRepository : IApiLogRepository
{
    private readonly MonitoringDbContext _dbContext;

    public ApiLogRepository(MonitoringDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> CountByApiIdAsync(Guid apiId, CancellationToken cancellationToken)
    {
        return _dbContext.ApiLogs.CountAsync(x => x.MonitoredApiId == apiId, cancellationToken);
    }

    public async Task AddAsync(ApiLog log, CancellationToken cancellationToken)
    {
        _dbContext.ApiLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApiLog>> GetByApiIdPagedAsync(
        Guid apiId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ApiLogs
            .AsNoTracking()
            .Where(x => x.MonitoredApiId == apiId)
            .OrderByDescending(x => x.CheckedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
}
