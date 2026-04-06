# Microservices API Monitoring Dashboard

## Introduction
Microservices API Monitoring Dashboard is a .NET 8 web application for observing the health and performance of distributed services. It aggregates data from multiple sources, provides real-time visualizations, and notifies teams when thresholds are exceeded.

## Problem
In microservices environments, teams struggle to:
- Correlate availability and latency across many services
- See real-time health signals without custom tooling
- Configure monitoring quickly for new services and data sources
- Detect issues early and respond consistently

## Solution
This project provides a unified dashboard with:
- Multi-source ingestion (websites and databases)
- Real-time updates via SignalR
- Metrics, alerts, and exports in a single UI
- Role-based access and simple configuration workflows

## Architecture
- **Clean architecture**: Domain, Application, Infrastructure, API layers
- **Background workers**: Continuous collectors for data sources
- **Collectors**:
  - Website collector (HTTP)
  - Database collector (SQL Server / PostgreSQL)
- **Storage**: EF Core with SQL Server, PostgreSQL, or InMemory
- **Real-time**: SignalR hub `/hubs/dashboard`
- **Auth**: JWT with Admin/Viewer roles

## Trade-offs
### Why polling instead of event-driven
- Polling is simple and works for external websites and databases that do not emit events.
- It avoids building and operating a message broker early on.
- Trade-off: increased load at short intervals and slower detection vs push-based signals.

### Why a simple UI
- The focus is on correctness and real-time data flow first.
- A minimal UI reduces complexity while validating core features.
- Trade-off: fewer interactions and less customization out of the box.

### Why a monolith structure
- Faster iteration and simpler deployment during early stages.
- Easier to debug end-to-end workflows.
- Trade-off: less independent scaling and deployment compared to microservices.

## Future Improvements
- Event-driven ingestion with a message broker for lower latency and reduced polling load.
- Multi-tenant dashboards with per-team access control.
- Advanced alerting (acknowledgements, routing, escalation policies).
- More visualization widgets (heatmaps, error budgets, trends).
- Source templates and configuration validation.
- Long-term storage optimizations and data retention policies.

## Features
- Aggregate data from multiple sources (websites + databases)
- Real-time charts and live updates
- Configurable data sources and collection intervals
- Alerts with threshold rules and webhook notifications
- Export datapoints to CSV
- Role-based access (Admin/Viewer)

## Screenshots
Add screenshots to `docs/images/` and update the links below.

![Dashboard Overview](docs/images/dashboard-overview.png)
![Alerts Panel](docs/images/alerts-panel.png)

## Quick Demo
1. Run the API:
   ```powershell
   dotnet run --project src/MonitoringDashboard.Api
   ```
2. Open the UI in your browser (URL printed in the console).
3. Login with the Admin account:
   - `admin` / `admin123`
4. Create a **Website** source and set an interval (e.g. 10s).
5. Watch the latency chart update in real time.
6. Create an alert rule and observe new alert events.
7. Use **Export CSV** to download the last 60 minutes of datapoints.

## API Docs
Swagger is available in Development at:
```
/swagger
```

Key endpoints:

**Auth**
- `POST /api/auth/login`

**Data Sources**
- `GET /api/data-sources`
- `POST /api/data-sources` (Admin)
- `PATCH /api/data-sources/{id}/toggle` (Admin)
- `GET /api/data-sources/{id}/datapoints`
- `GET /api/data-sources/{id}/stats`
- `GET /api/data-sources/{id}/export`

**Alerts**
- `GET /api/alert-rules`
- `POST /api/alert-rules` (Admin)
- `PATCH /api/alert-rules/{id}/toggle` (Admin)
- `GET /api/alert-events`

**SignalR**
- Hub: `/hubs/dashboard`
- Events: `monitoring:datapoint-created`, `monitoring:alert-triggered`

## How to run

### Prerequisites
- .NET 8 SDK

### Run with InMemory (no DB required)
This is the default for development.

```powershell
dotnet run --project src/MonitoringDashboard.Api
```

Open the UI at the URL shown in the console (e.g. `https://localhost:7xxx/`).

**Default credentials (Development):**
- Admin: `admin` / `admin123`
- Viewer: `viewer` / `viewer123`

### Run with SQL Server or PostgreSQL
Update `src/MonitoringDashboard.Api/appsettings.json`:

```json
{
  "DatabaseProvider": "SqlServer",
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=MonitoringDashboard;..."
  }
}
```

Or for PostgreSQL:

```json
{
  "DatabaseProvider": "Postgres",
  "ConnectionStrings": {
    "DefaultConnection": "Host=...;Database=MonitoringDashboard;Username=...;Password=..."
  }
}
```

Then run:

```powershell
dotnet run --project src/MonitoringDashboard.Api
```

### Optional: apply migrations (SQL Server/PostgreSQL)
```powershell
dotnet tool run dotnet-ef migrations add InitialCreate -p src/MonitoringDashboard.Infrastructure -s src/MonitoringDashboard.Api
dotnet tool run dotnet-ef database update -p src/MonitoringDashboard.Infrastructure -s src/MonitoringDashboard.Api
```
