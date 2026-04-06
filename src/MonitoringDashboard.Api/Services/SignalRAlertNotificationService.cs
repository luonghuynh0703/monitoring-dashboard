using Microsoft.AspNetCore.SignalR;
using MonitoringDashboard.Api.Hubs;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Api.Services;

public class SignalRAlertNotificationService : IAlertNotificationService
{
    private readonly IHubContext<DashboardHub> _hubContext;

    public SignalRAlertNotificationService(IHubContext<DashboardHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyAsync(AlertEvent alertEvent, DataSource source, CancellationToken cancellationToken)
    {
        return _hubContext.Clients.All.SendAsync(
            "monitoring:alert-triggered",
            new
            {
                SourceId = source.Id,
                SourceName = source.Name,
                AlertEvent = AlertEventDto.FromEntity(alertEvent)
            },
            cancellationToken);
    }
}
