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

    public async Task<AlertEvent?> AcknowledgeAsync(Guid id, bool isAcknowledged, CancellationToken cancellationToken)
    {
        var alertEvent = await _repository.GetByIdAsync(id, cancellationToken);
        if (alertEvent is null)
        {
            return null;
        }

        if (alertEvent.IsAcknowledged != isAcknowledged)
        {
            alertEvent.IsAcknowledged = isAcknowledged;
            await _repository.UpdateAsync(alertEvent, cancellationToken);
        }

        return alertEvent;
    }
}
