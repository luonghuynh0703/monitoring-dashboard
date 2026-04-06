using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.DTOs;

public class MonitoredApiDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = "GET";
    public int IntervalSeconds { get; set; }
    public int TimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public static MonitoredApiDto FromEntity(MonitoredApi api)
    {
        return new MonitoredApiDto
        {
            Id = api.Id,
            Name = api.Name,
            Url = api.Url,
            HttpMethod = api.HttpMethod,
            IntervalSeconds = api.IntervalSeconds,
            TimeoutSeconds = api.TimeoutSeconds,
            IsActive = api.IsActive,
            CreatedAtUtc = api.CreatedAtUtc
        };
    }
}
