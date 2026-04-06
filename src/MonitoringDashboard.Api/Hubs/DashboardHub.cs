using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MonitoringDashboard.Api.Hubs;

[Authorize]
public class DashboardHub : Hub
{
}
