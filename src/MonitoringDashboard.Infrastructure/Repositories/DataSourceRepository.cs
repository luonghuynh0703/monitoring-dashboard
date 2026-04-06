using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Infrastructure.Repositories;

public class DataSourceRepository : IDataSourceRepository
{
    private readonly MonitoringDbContext _dbContext;

    public DataSourceRepository(MonitoringDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<DataSource>> GetActiveAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.DataSources
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DataSource>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.DataSources
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<DataSource?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.DataSources
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task AddAsync(DataSource source, CancellationToken cancellationToken)
    {
        _dbContext.DataSources.Add(source);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(DataSource source, CancellationToken cancellationToken)
    {
        _dbContext.DataSources.Update(source);
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
