using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Infrastructure.Repositories;

public class AlertRuleRepository : IAlertRuleRepository
{
    private readonly MonitoringDbContext _dbContext;

    public AlertRuleRepository(MonitoringDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<AlertRule>> GetActiveBySourceAsync(
        Guid dataSourceId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.AlertRules
            .AsNoTracking()
            .Where(x => x.DataSourceId == dataSourceId && x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AlertRule>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.AlertRules
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<AlertRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.AlertRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task AddAsync(AlertRule rule, CancellationToken cancellationToken)
    {
        _dbContext.AlertRules.Add(rule);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(AlertRule rule, CancellationToken cancellationToken)
    {
        _dbContext.AlertRules.Update(rule);
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(AlertRule rule, CancellationToken cancellationToken)
    {
        _dbContext.AlertRules.Remove(rule);
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
