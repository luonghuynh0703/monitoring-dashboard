using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public class AlertEventService : IAlertEventService
{
    private readonly IAlertEventRepository _repository;

    public AlertEventService(IAlertEventRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<AlertEvent>> GetLatestAsync(int limit, CancellationToken cancellationToken)
    {
        return _repository.GetLatestAsync(limit, cancellationToken);
    }
}
