namespace MonitoringDashboard.Domain.Entities;

public class DataSource
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DataSourceType Type { get; set; }
    public string ConfigJson { get; set; } = "{}";
    public int IntervalSeconds { get; set; } = 60;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<DataPoint> DataPoints { get; set; } = new List<DataPoint>();
}
