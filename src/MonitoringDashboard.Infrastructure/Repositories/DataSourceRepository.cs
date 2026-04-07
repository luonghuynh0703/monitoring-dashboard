using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Abstractions;
using System.Text.Json;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Infrastructure.Repositories;

public class DataSourceRepository : IDataSourceRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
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

    public async Task<DataSource?> GetByTelemetryApiKeyAsync(string apiKey, CancellationToken cancellationToken)
    {
        var sources = await _dbContext.DataSources
            .AsNoTracking()
            .Where(x => x.Type == DataSourceType.Telemetry)
            .ToListAsync(cancellationToken);

        foreach (var source in sources)
        {
            TelemetrySourceConfig? config = null;
            try
            {
                config = JsonSerializer.Deserialize<TelemetrySourceConfig>(source.ConfigJson, JsonOptions);
            }
            catch (JsonException)
            {
            }

            if (config is not null &&
                !string.IsNullOrWhiteSpace(config.ApiKey) &&
                string.Equals(config.ApiKey, apiKey, StringComparison.Ordinal))
            {
                return source;
            }
        }

        return null;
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

    public Task DeleteAsync(DataSource source, CancellationToken cancellationToken)
    {
        _dbContext.DataSources.Remove(source);
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
