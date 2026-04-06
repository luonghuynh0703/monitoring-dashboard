using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace MonitoringDashboard.Infrastructure.Persistence;

public class MonitoringDbContextFactory : IDesignTimeDbContextFactory<MonitoringDbContext>
{
    public MonitoringDbContext CreateDbContext(string[] args)
    {
        var basePath = ResolveApiProjectPath();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var optionsBuilder = new DbContextOptionsBuilder<MonitoringDbContext>();
        var provider = configuration.GetValue<string>("DatabaseProvider");
        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new InvalidOperationException("Database provider is missing. Set 'DatabaseProvider' in appsettings.");
        }

        if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            var databaseName = configuration.GetValue<string>("InMemoryDatabaseName");
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                databaseName = "MonitoringDashboard";
            }

            optionsBuilder.UseInMemoryDatabase(databaseName);
        }
        else if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
            }

            optionsBuilder.UseSqlServer(connectionString);
        }
        else if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
                 provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
                 provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase))
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
            }

            optionsBuilder.UseNpgsql(connectionString);
        }
        else
        {
            throw new InvalidOperationException($"Unsupported database provider '{provider}'.");
        }

        return new MonitoringDbContext(optionsBuilder.Options);
    }

    private static string ResolveApiProjectPath()
    {
        var current = Directory.GetCurrentDirectory();
        var candidates = new[]
        {
            current,
            Path.Combine(current, "src", "MonitoringDashboard.Api"),
            Path.GetFullPath(Path.Combine(current, "..", "MonitoringDashboard.Api")),
            Path.GetFullPath(Path.Combine(current, "..", "..", "MonitoringDashboard.Api"))
        };

        foreach (var candidate in candidates)
        {
            var appsettingsPath = Path.Combine(candidate, "appsettings.json");
            if (File.Exists(appsettingsPath))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            "Could not locate appsettings.json for MonitoringDashboard.Api.");
    }
}
