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

    public async Task<DataSource?> UpdateAsync(Guid id, UpdateDataSourceRequest request, CancellationToken cancellationToken)
    {
        var source = await _repository.GetByIdAsync(id, cancellationToken);
        if (source is null)
        {
            return null;
        }

        var type = ParseType(request.Type);
        var configJson = type == DataSourceType.Telemetry
            ? BuildTelemetryConfigJson(source.ConfigJson, request)
            : BuildConfigJson(type, request);

        source.Name = request.Name.Trim();
        source.Type = type;
        source.ConfigJson = configJson;
        source.IntervalSeconds = request.IntervalSeconds;
        source.IsActive = request.IsActive;

        await _repository.UpdateAsync(source, cancellationToken);
        return source;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var source = await _repository.GetByIdAsync(id, cancellationToken);
        if (source is null)
        {
            return false;
        }

        await _repository.DeleteAsync(source, cancellationToken);
        return true;
    }

    public async Task<DataSourceConfigDto?> GetConfigAsync(Guid id, CancellationToken cancellationToken)
    {
        var source = await _repository.GetByIdAsync(id, cancellationToken);
        if (source is null)
        {
            return null;
        }

        var dto = new DataSourceConfigDto
        {
            Type = source.Type.ToString(),
            RawConfigJson = string.IsNullOrWhiteSpace(source.ConfigJson) ? "{}" : source.ConfigJson
        };

        if (source.Type == DataSourceType.Website)
        {
            dto.WebsiteConfig = JsonSerializer.Deserialize<WebsiteSourceConfig>(dto.RawConfigJson, JsonOptions);
        }
        else if (source.Type == DataSourceType.Database)
        {
            dto.DatabaseConfig = JsonSerializer.Deserialize<DatabaseSourceConfig>(dto.RawConfigJson, JsonOptions);
        }
        else if (source.Type == DataSourceType.Telemetry)
        {
            dto.TelemetryConfig = JsonSerializer.Deserialize<TelemetrySourceConfig>(dto.RawConfigJson, JsonOptions);
        }

        return dto;
    }

    public async Task<string?> RotateTelemetryApiKeyAsync(Guid id, CancellationToken cancellationToken)
    {
        var source = await _repository.GetByIdAsync(id, cancellationToken);
        if (source is null || source.Type != DataSourceType.Telemetry)
        {
            return null;
        }

        TelemetrySourceConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<TelemetrySourceConfig>(source.ConfigJson, JsonOptions);
        }
        catch (JsonException)
        {
            config = new TelemetrySourceConfig();
        }

        config ??= new TelemetrySourceConfig();
        config.ApiKey = GenerateApiKey();

        source.ConfigJson = JsonSerializer.Serialize(config, JsonOptions);
        await _repository.UpdateAsync(source, cancellationToken);

        return config.ApiKey;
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

        if (type.Equals("Telemetry", StringComparison.OrdinalIgnoreCase))
        {
            return DataSourceType.Telemetry;
        }

        throw new InvalidOperationException("Unsupported data source type.");
    }

    private static string BuildConfigJson(DataSourceType type, CreateDataSourceRequest request)
    {
        if (type == DataSourceType.Website)
        {
            var config = request.WebsiteConfig ?? new WebsiteSourceConfig();
            config.Url = config.Url?.Trim() ?? string.Empty;
            config.Methods = NormalizeMethods(config.Methods, config.Method);
            config.Method = config.Methods[0];

            if (string.IsNullOrWhiteSpace(config.Url))
            {
                throw new InvalidOperationException("Website config requires a URL.");
            }

            return JsonSerializer.Serialize(config, JsonOptions);
        }

        if (type == DataSourceType.Database)
        {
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

        var telemetryConfig = request.TelemetryConfig ?? new TelemetrySourceConfig();
        telemetryConfig.ApiKey = string.IsNullOrWhiteSpace(telemetryConfig.ApiKey)
            ? GenerateApiKey()
            : telemetryConfig.ApiKey.Trim();
        telemetryConfig.Environment = string.IsNullOrWhiteSpace(telemetryConfig.Environment)
            ? null
            : telemetryConfig.Environment.Trim();

        return JsonSerializer.Serialize(telemetryConfig, JsonOptions);
    }

    private static string BuildConfigJson(DataSourceType type, UpdateDataSourceRequest request)
    {
        if (type == DataSourceType.Website)
        {
            var config = request.WebsiteConfig ?? new WebsiteSourceConfig();
            config.Url = config.Url?.Trim() ?? string.Empty;
            config.Methods = NormalizeMethods(config.Methods, config.Method);
            config.Method = config.Methods[0];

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

        if (type == DataSourceType.Database)
        {
            if (string.IsNullOrWhiteSpace(dbConfig.ConnectionString))
            {
                throw new InvalidOperationException("Database config requires a connection string.");
            }

            return JsonSerializer.Serialize(dbConfig, JsonOptions);
        }

        return JsonSerializer.Serialize(dbConfig, JsonOptions);
    }

    private static List<string> NormalizeMethods(IEnumerable<string>? methods, string? fallbackMethod)
    {
        var normalized = methods?
            .Where(method => !string.IsNullOrWhiteSpace(method))
            .Select(method => method.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()
            ?? new List<string>();

        if (normalized.Count == 0)
        {
            var method = string.IsNullOrWhiteSpace(fallbackMethod) ? "GET" : fallbackMethod.Trim().ToUpperInvariant();
            normalized.Add(method);
        }

        return normalized;
    }

    private static string BuildTelemetryConfigJson(string existingConfigJson, UpdateDataSourceRequest request)
    {
        TelemetrySourceConfig? existing = null;
        try
        {
            existing = JsonSerializer.Deserialize<TelemetrySourceConfig>(existingConfigJson, JsonOptions);
        }
        catch (JsonException)
        {
        }

        var apiKey = request.TelemetryConfig?.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            apiKey = string.IsNullOrWhiteSpace(existing?.ApiKey) ? GenerateApiKey() : existing!.ApiKey;
        }

        var environment = request.TelemetryConfig?.Environment;
        if (string.IsNullOrWhiteSpace(environment))
        {
            environment = existing?.Environment;
        }

        var telemetryConfig = new TelemetrySourceConfig
        {
            ApiKey = apiKey.Trim(),
            Environment = string.IsNullOrWhiteSpace(environment) ? null : environment.Trim()
        };

        return JsonSerializer.Serialize(telemetryConfig, JsonOptions);
    }

    private static string GenerateApiKey()
    {
        var bytes = new byte[32];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes);
    }
}
