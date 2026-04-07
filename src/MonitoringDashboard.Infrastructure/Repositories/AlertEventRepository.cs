using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Infrastructure.Repositories;

public class AlertEventRepository : IAlertEventRepository
{
    private readonly MonitoringDbContext _dbContext;

    public AlertEventRepository(MonitoringDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(AlertEvent alertEvent, CancellationToken cancellationToken)
    {
        _dbContext.AlertEvents.Add(alertEvent);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AlertEvent>> GetLatestAsync(int limit, CancellationToken cancellationToken)
    {
        return await _dbContext.AlertEvents
            .AsNoTracking()
            .OrderByDescending(x => x.TriggeredAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public Task<AlertEvent?> GetLatestForRuleAsync(Guid alertRuleId, CancellationToken cancellationToken)
    {
        return _dbContext.AlertEvents
            .OrderByDescending(x => x.TriggeredAtUtc)
            .FirstOrDefaultAsync(x => x.AlertRuleId == alertRuleId, cancellationToken);
    }

    public Task<AlertEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.AlertEvents.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task UpdateAsync(AlertEvent alertEvent, CancellationToken cancellationToken)
    {
        _dbContext.AlertEvents.Update(alertEvent);
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
