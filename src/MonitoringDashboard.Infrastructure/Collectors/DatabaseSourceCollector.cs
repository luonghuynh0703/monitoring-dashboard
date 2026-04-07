using System.Data.Common;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;
using Npgsql;

namespace MonitoringDashboard.Infrastructure.Collectors;

public class DatabaseSourceCollector : ISourceCollector
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public bool CanHandle(DataSource source)
    {
        return source.Type == DataSourceType.Database;
    }

    public async Task<IReadOnlyList<CollectorResult>> CollectAsync(DataSource source, CancellationToken cancellationToken)
    {
        DatabaseSourceConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<DatabaseSourceConfig>(source.ConfigJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            return new List<CollectorResult>
            {
                CollectorResult.Failure(0, 0, $"Invalid config: {ex.Message}", shouldRetry: false)
            };
        }

        if (config is null || string.IsNullOrWhiteSpace(config.ConnectionString))
        {
            return new List<CollectorResult>
            {
                CollectorResult.Failure(0, 0, "Missing connection string.", shouldRetry: false)
            };
        }

        var provider = config.Provider?.Trim();
        if (string.IsNullOrWhiteSpace(provider))
        {
            return new List<CollectorResult>
            {
                CollectorResult.Failure(0, 0, "Missing database provider.", shouldRetry: false)
            };
        }

        var stopwatch = Stopwatch.StartNew();

        try
        {
            await using var connection = CreateConnection(provider, config.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = string.IsNullOrWhiteSpace(config.Query) ? "SELECT 1" : config.Query;
            command.CommandTimeout = 10;

            await command.ExecuteScalarAsync(cancellationToken);

            stopwatch.Stop();
            return new List<CollectorResult>
            {
                CollectorResult.Success(200, stopwatch.ElapsedMilliseconds)
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new List<CollectorResult>
            {
                CollectorResult.Failure(500, stopwatch.ElapsedMilliseconds, ex.Message, shouldRetry: true)
            };
        }
    }

    private static DbConnection CreateConnection(string provider, string connectionString)
    {
        if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            return new SqlConnection(connectionString);
        }

        if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
            provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
            provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase))
        {
            return new NpgsqlConnection(connectionString);
        }

        throw new InvalidOperationException($"Unsupported database provider '{provider}'.");
    }
}
