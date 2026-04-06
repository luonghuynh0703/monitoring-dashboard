using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Abstractions;

public interface IAlertEvaluationService
{
    Task EvaluateAsync(DataSource source, CancellationToken cancellationToken);
}
