using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Infrastructure.Repositories;

public class DataPointRepository : IDataPointRepository
{
    private readonly MonitoringDbContext _dbContext;

    public DataPointRepository(MonitoringDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(DataPoint point, CancellationToken cancellationToken)
    {
        _dbContext.DataPoints.Add(point);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DataPoint>> GetLatestBySourceAsync(
        Guid dataSourceId,
        int limit,
        CancellationToken cancellationToken)
    {
        return await _dbContext.DataPoints
            .AsNoTracking()
            .Where(x => x.DataSourceId == dataSourceId)
            .OrderByDescending(x => x.CollectedAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DataPoint>> GetBySourceRangeAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        return await _dbContext.DataPoints
            .AsNoTracking()
            .Where(x => x.DataSourceId == dataSourceId &&
                        x.CollectedAtUtc >= fromUtc &&
                        x.CollectedAtUtc <= toUtc)
            .OrderByDescending(x => x.CollectedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
