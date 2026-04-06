using System.Text.Json;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public class DataSourceService : IDataSourceService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IDataSourceRepository _repository;

    public DataSourceService(IDataSourceRepository repository)
    {
        _repository = repository;
    }

    public async Task<DataSource> CreateAsync(CreateDataSourceRequest request, CancellationToken cancellationToken)
    {
        var type = ParseType(request.Type);
        var configJson = BuildConfigJson(type, request);

        var source = new DataSource
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Type = type,
            ConfigJson = configJson,
            IntervalSeconds = request.IntervalSeconds,
            IsActive = request.IsActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _repository.AddAsync(source, cancellationToken);
        return source;
    }

    public Task<IReadOnlyList<DataSource>> GetAllAsync(CancellationToken cancellationToken)
    {
        return _repository.GetAllAsync(cancellationToken);
    }

    public async Task<DataSource?> ToggleActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var source = await _repository.GetByIdAsync(id, cancellationToken);
        if (source is null)
        {
            return null;
        }

        if (source.IsActive != isActive)
        {
            source.IsActive = isActive;
            await _repository.UpdateAsync(source, cancellationToken);
        }

        return source;
    }

    private static DataSourceType ParseType(string type)
    {
        if (type.Equals("Website", StringComparison.OrdinalIgnoreCase))
        {
            return DataSourceType.Website;
        }

        if (type.Equals("Database", StringComparison.OrdinalIgnoreCase))
        {
            return DataSourceType.Database;
        }

        throw new InvalidOperationException("Unsupported data source type.");
    }

    private static string BuildConfigJson(DataSourceType type, CreateDataSourceRequest request)
    {
        if (type == DataSourceType.Website)
        {
            var config = request.WebsiteConfig ?? new WebsiteSourceConfig();
            config.Url = config.Url?.Trim() ?? string.Empty;
            config.Method = string.IsNullOrWhiteSpace(config.Method) ? "GET" : config.Method.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(config.Url))
            {
                throw new InvalidOperationException("Website config requires a URL.");
            }

            return JsonSerializer.Serialize(config, JsonOptions);
        }

        var dbConfig = request.DatabaseConfig ?? new DatabaseSourceConfig();
        dbConfig.ConnectionString = dbConfig.ConnectionString?.Trim() ?? string.Empty;
        dbConfig.Provider = string.IsNullOrWhiteSpace(dbConfig.Provider) ? "SqlServer" : dbConfig.Provider.Trim();
        dbConfig.Query = string.IsNullOrWhiteSpace(dbConfig.Query) ? "SELECT 1" : dbConfig.Query;

        if (string.IsNullOrWhiteSpace(dbConfig.ConnectionString))
        {
            throw new InvalidOperationException("Database config requires a connection string.");
        }

        return JsonSerializer.Serialize(dbConfig, JsonOptions);
    }
}
