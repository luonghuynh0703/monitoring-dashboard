## System Overview
Microservices API Monitoring Dashboard is a .NET 8 web application that collects health and performance metrics from websites and databases. It stores data in a relational database, exposes a secured API, and delivers real-time updates to a web UI via SignalR.

## Components
- **UI (Static Web App)**: HTML/JS dashboard for login, source management, charts, alerts, and exports.
- **API Layer**: ASP.NET Core controllers for authentication, data sources, datapoints, and alerts.
- **Background Workers**:
  - `DataSourceMonitoringBackgroundService` polls active sources and stores datapoints.
  - `ApiMonitoringBackgroundService` monitors API endpoints (legacy support).
- **Collectors**:
  - `WebsiteSourceCollector` for HTTP checks.
  - `DatabaseSourceCollector` for DB query checks (SQL Server/PostgreSQL).
- **Domain**: Entities such as `DataSource`, `DataPoint`, `AlertRule`, `AlertEvent`.
- **Infrastructure**: EF Core DbContext, repositories, alert evaluation, and notification services.
- **Real-time Hub**: SignalR hub at `/hubs/dashboard` for datapoint and alert events.

## Data Flow
1. **User logs in** → API returns JWT.
2. **UI fetches sources** and datapoints using JWT.
3. **Background service polls sources**:
   - Selects active data sources.
   - Uses the appropriate collector to gather metrics.
   - Saves `DataPoint` records.
4. **Alert evaluation** checks rules and persists `AlertEvent` when thresholds are exceeded.
5. **SignalR broadcasts**:
   - `monitoring:datapoint-created`
   - `monitoring:alert-triggered`
6. **UI updates charts and alerts** in real time.

## Diagram (Mermaid)
```mermaid
flowchart LR
  UI[Web UI] -->|Login| AUTH[AuthController]
  AUTH -->|JWT| UI

  UI -->|JWT + REST| API[API Controllers]
  UI -->|SignalR (JWT)| HUB[DashboardHub]

  API -->|CRUD Sources| SRC[DataSourcesController]
  API -->|Stats/Export| STATS[Stats/Export Endpoints]
  API -->|Alerts| ALERTS[Alert Controllers]

  SRC -->|EF Core| DB[(Database)]
  STATS -->|EF Core| DB
  ALERTS -->|EF Core| DB

  WORKER[DataSourceMonitoringBackgroundService] -->|Poll Active Sources| COLLECTORS[Collectors]
  COLLECTORS -->|Datapoints| DB

  ALERT_EVAL[Alert Evaluation] -->|AlertEvent| DB
  ALERT_EVAL -->|Notify| HUB

  DB -->|Read| API
  HUB -->|Push datapoints/alerts| UI
```

## Diagram (Detailed Collection Flow)
```mermaid
flowchart TD
  SCHED[Scheduler Loop] -->|Select Active Sources| SOURCES[DataSources]
  SOURCES -->|Website| WEB[WebsiteSourceCollector]
  SOURCES -->|Database| DB_COL[DatabaseSourceCollector]

  WEB -->|HTTP Request| TARGET[Website/Service]
  DB_COL -->|SQL Query| DB_TARGET[(Database)]

  WEB -->|CollectorResult| RES[CollectorResult]
  DB_COL -->|CollectorResult| RES

  RES -->|Create DataPoint| DP[DataPoint]
  DP -->|Persist| DB[(Database)]

  DP -->|Evaluate Rules| RULES[AlertRules]
  RULES -->|Trigger| EVENT[AlertEvent]
  EVENT -->|Persist| DB

  EVENT -->|SignalR Notify| HUB[DashboardHub]
  DP -->|SignalR Notify| HUB
```

## Diagram (Auth and Provider Selection)
```mermaid
flowchart LR
  UI[Web UI] -->|Login| AUTH[AuthController]
  AUTH -->|JWT Token| UI

  UI -->|Bearer Token| API[Protected Controllers]
  UI -->|SignalR Token| HUB[DashboardHub]

  API -->|Authorize| RBAC[Role Check]
  RBAC -->|Admin/Viewer| ACTIONS[Allowed Actions]

  CONFIG[appsettings.json] -->|DatabaseProvider| DI[Infrastructure DI]
  DI -->|SqlServer| SQL[(SQL Server)]
  DI -->|Postgres| PG[(PostgreSQL)]
  DI -->|InMemory| MEM[(InMemory DB)]
```
