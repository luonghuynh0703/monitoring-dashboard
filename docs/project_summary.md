# Microservices API Monitoring Dashboard — Project Summary

## Overview

A **.NET 8** full-stack web application that monitors the health and performance of distributed services. It collects metrics from websites and databases, displays them in a real-time dashboard, and fires alerts when thresholds are breached.

---

## Technology Stack

| Concern | Technology |
|---|---|
| Runtime | .NET 8 |
| API Framework | ASP.NET Core (Controllers) |
| Real-time | SignalR (`/hubs/dashboard`) |
| ORM / Persistence | Entity Framework Core 8 |
| Databases | SQL Server, PostgreSQL (Npgsql), InMemory |
| Auth | JWT Bearer — Admin / Viewer roles |
| UI | Vanilla HTML + JavaScript (served as static files in `wwwroot/`) |
| API Docs | Swagger / OpenAPI (Development only) |
| Testing | NUnit / xUnit (15 test files) |

---

## Solution Structure

```
MonitoringDashboard/
├── src/
│   ├── MonitoringDashboard.Domain          # Core entities (no dependencies)
│   ├── MonitoringDashboard.Application     # Business logic + interfaces
│   ├── MonitoringDashboard.Infrastructure  # EF Core, repos, collectors, alert eval
│   └── MonitoringDashboard.Api             # Controllers, background services, SignalR hub, UI
├── tests/
│   └── MonitoringDashboard.Tests           # 15 unit/integration test files
└── docs/                                   # Architecture diagrams, SQL scripts, AI-usage notes
```

---

## Layer Breakdown

### 1. Domain (`MonitoringDashboard.Domain`)
Pure entity definitions — **no external dependencies**.

| Entity | Purpose |
|---|---|
| `DataSource` | A monitored target (website or database) |
| `DataPoint` | A single collected metric sample |
| `AlertRule` | A threshold rule on a data source |
| `AlertEvent` | A triggered alert instance |
| `MonitoredApi` | Legacy monitored API endpoint |
| `ApiLog` | Log of an API health-check result |
| `DataSourceType` | Enum: `Website` / `Database` |

---

### 2. Application (`MonitoringDashboard.Application`)
Business logic services and repository/service **interfaces** only.

**Services:**
- `DataSourceService` — CRUD, toggle active, stats
- `DataPointService` — collection, stats, CSV export
- `AlertRuleService` — create/toggle rules
- `AlertEventService` — query alert history
- `TelemetryIngestService` — ingest telemetry from external SDKs
- `MonitoredApiService` / `ApiLogService` — legacy API monitoring

**Key Interfaces (Abstractions):**
- `IDataSourceRepository`, `IDataPointRepository`, `IAlertRuleRepository`, `IAlertEventRepository`
- `IMonitoredApiRepository`, `IApiLogRepository`
- `ISourceCollector` — contract for pluggable collectors
- `IAlertEvaluationService`, `IAlertNotificationService`

---

### 3. Infrastructure (`MonitoringDashboard.Infrastructure`)
Implements all application abstractions.

| Component | Details |
|---|---|
| `MonitoringDbContext` | EF Core context with Configurations folder |
| `MonitoringDbContextFactory` | Design-time factory for migrations |
| Repositories (6) | EF Core implementations of all interfaces |
| `WebsiteSourceCollector` | HTTP health-check via `HttpClient` |
| `DatabaseSourceCollector` | SQL query-based health-check (SQL Server/PostgreSQL) |
| `AlertEvaluationService` | Evaluates active alert rules against new datapoints |
| DI Registration | Provider-switched DB setup (InMemory / SqlServer / Postgres) |

---

### 4. API (`MonitoringDashboard.Api`)
The host project — wires everything together.

**Controllers:**
| Controller | Endpoints |
|---|---|
| `AuthController` | `POST /api/auth/login` |
| `DataSourcesController` | CRUD, toggle, datapoints, stats, export CSV |
| `AlertRulesController` | CRUD, toggle rules (Admin only) |
| `AlertEventsController` | Query alert events |
| `MonitoredApisController` | Legacy API monitoring |
| `TelemetryController` | Ingest external telemetry |

**Background Services (Hosted):**
| Service | Role |
|---|---|
| `DataSourceMonitoringBackgroundService` | Primary polling loop — collects datapoints from active sources, runs alert evaluation, broadcasts via SignalR |
| `ApiMonitoringBackgroundService` | Legacy: monitors `MonitoredApi` endpoints |
| `MonitoringPollingService` | Additional polling coordination |

**SignalR Hub:** `DashboardHub` at `/hubs/dashboard`
- Event: `monitoring:datapoint-created`
- Event: `monitoring:alert-triggered`

**UI:** Vanilla HTML/JS in `wwwroot/` (`index.html` + `app.js` ~34KB)

---

## Data Flow

```mermaid
flowchart LR
  UI[Web UI] -->|Login| AUTH[AuthController]
  AUTH -->|JWT| UI
  UI -->|JWT + REST| API[API Controllers]
  UI -->|SignalR JWT| HUB[DashboardHub]

  WORKER[DataSourceMonitoringBackgroundService] -->|Poll| COLLECTORS[Collectors]
  COLLECTORS -->|Website HTTP| SITE[Target Website]
  COLLECTORS -->|SQL Query| DBEXT[(External DB)]
  COLLECTORS -->|DataPoint| DB[(Monitoring DB)]

  DB -->|Read| API
  DB -->|Alert Eval| EVAL[AlertEvaluationService]
  EVAL -->|AlertEvent| DB
  EVAL -->|Notify| HUB
  HUB -->|Push events| UI
```

---

## Authentication & Authorization

- **JWT Bearer** with configurable issuer/audience/signing key
- **Roles:** `Admin` (full CRUD) / `Viewer` (read-only)
- SignalR connections authenticate via `?access_token=` query string

---

## Database Configuration

Configured via `appsettings.json` — no code changes required to switch providers:

| `DatabaseProvider` | Backend |
|---|---|
| `InMemory` | In-memory (default for development) |
| `SqlServer` | Microsoft SQL Server |
| `Postgres` / `PostgreSQL` / `Npgsql` | PostgreSQL |

Migrations reside in `Infrastructure/Migrations/`.

---

## Test Coverage

**15 test files** covering all major components:

| Area | Test File |
|---|---|
| Repositories | `AlertEventRepositoryTests`, `ApiLogRepositoryTests`, `DataPointRepositoryTests`, `DataSourceRepositoryTests`, `MonitoredApiRepositoryTests` |
| Services | `AlertEventServiceTests`, `AlertRuleServiceTests`, `ApiLogServiceTests`, `DataPointServiceTests`, `DataSourceServiceTests`, `MonitoredApiServiceTests` |
| Background Services | `ApiMonitoringBackgroundServiceTests`, `DataSourceMonitoringBackgroundServiceTests`, `MonitoringPollingServiceTests` |

---

## Key Design Decisions & Trade-offs

| Decision | Reason | Trade-off |
|---|---|---|
| **Polling** over event-driven | Works for external targets with no event emitters; simpler to operate | Higher load at short intervals; slower detection than push-based |
| **Monolith structure** | Faster iteration; easier end-to-end debugging | Less independent scaling vs. microservices |
| **Minimal UI** | Focus on correctness and real-time data flow first | Fewer interactions and less customization |

---

## Planned Future Improvements

- Event-driven ingestion with a message broker (lower latency)
- Multi-tenant dashboards with per-team access control
- Advanced alerting (acknowledgements, escalation policies)
- More visualization widgets (heatmaps, error budgets)
- Source templates & configuration validation
- Long-term storage optimizations and data retention policies
