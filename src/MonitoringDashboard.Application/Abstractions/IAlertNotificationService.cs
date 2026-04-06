using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IAlertNotificationService
{
    Task NotifyAsync(AlertEvent alertEvent, DataSource source, CancellationToken cancellationToken);
}
