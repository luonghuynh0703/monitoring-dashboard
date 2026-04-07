namespace MonitoringDashboard.Domain.Entities;

public class DataPoint
{
    public Guid Id { get; set; }
    public Guid DataSourceId { get; set; }
    public DataSource? DataSource { get; set; }
    public string? Method { get; set; }
    public string? Endpoint { get; set; }
    public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CollectedAtUtc { get; set; } = DateTime.UtcNow;
}
