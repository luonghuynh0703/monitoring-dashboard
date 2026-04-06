using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.DTOs;

public class DataSourceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int IntervalSeconds { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public static DataSourceDto FromEntity(DataSource source)
    {
        return new DataSourceDto
        {
            Id = source.Id,
            Name = source.Name,
            Type = source.Type.ToString(),
            IntervalSeconds = source.IntervalSeconds,
            IsActive = source.IsActive,
            CreatedAtUtc = source.CreatedAtUtc
        };
    }
}
