using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Infrastructure.Repositories;

public class MonitoredApiRepository : IMonitoredApiRepository
{
    private readonly MonitoringDbContext _dbContext;

    public MonitoredApiRepository(MonitoringDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<MonitoredApi>> GetActiveAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.MonitoredApis
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MonitoredApi>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.MonitoredApis
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<MonitoredApi?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.MonitoredApis
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task AddAsync(MonitoredApi api, CancellationToken cancellationToken)
    {
        _dbContext.MonitoredApis.Add(api);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(MonitoredApi api, CancellationToken cancellationToken)
    {
        _dbContext.MonitoredApis.Update(api);
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
