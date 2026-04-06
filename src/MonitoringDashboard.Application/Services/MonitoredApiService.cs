using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public class MonitoredApiService : IMonitoredApiService
{
    private readonly IMonitoredApiRepository _repository;

    public MonitoredApiService(IMonitoredApiRepository repository)
    {
        _repository = repository;
    }

    public async Task<MonitoredApi> CreateAsync(
        CreateMonitoredApiRequest request,
        CancellationToken cancellationToken)
    {
        var api = new MonitoredApi
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Url = request.Url.Trim(),
            HttpMethod = request.HttpMethod.Trim().ToUpperInvariant(),
            IntervalSeconds = request.IntervalSeconds,
            TimeoutSeconds = request.TimeoutSeconds,
            IsActive = request.IsActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _repository.AddAsync(api, cancellationToken);
        return api;
    }

    public Task<IReadOnlyList<MonitoredApi>> GetAllAsync(CancellationToken cancellationToken)
    {
        return _repository.GetAllAsync(cancellationToken);
    }

    public async Task<MonitoredApi?> ToggleActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var api = await _repository.GetByIdAsync(id, cancellationToken);
        if (api is null)
        {
            return null;
        }

        if (api.IsActive != isActive)
        {
            api.IsActive = isActive;
            await _repository.UpdateAsync(api, cancellationToken);
        }

        return api;
    }
}
