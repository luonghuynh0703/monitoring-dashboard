CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

CREATE TABLE "MonitoredApi" (
    "Id" uniqueidentifier NOT NULL,
    "Name" nvarchar(200) NOT NULL,
    "Url" nvarchar(2000) NOT NULL,
    "HttpMethod" nvarchar(10) NOT NULL,
    "IntervalSeconds" int NOT NULL DEFAULT 60,
    "TimeoutSeconds" int NOT NULL DEFAULT 10,
    "IsActive" bit NOT NULL,
    "CreatedAtUtc" datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT "PK_MonitoredApi" PRIMARY KEY ("Id")
);

CREATE TABLE "ApiLog" (
    "Id" uniqueidentifier NOT NULL,
    "MonitoredApiId" uniqueidentifier NOT NULL,
    "IsSuccess" bit NOT NULL,
    "StatusCode" int NOT NULL,
    "ResponseTimeMs" bigint NOT NULL,
    "ErrorMessage" nvarchar(2000),
    "CheckedAtUtc" datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT "PK_ApiLog" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ApiLog_MonitoredApi_MonitoredApiId" FOREIGN KEY ("MonitoredApiId") REFERENCES "MonitoredApi" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_ApiLog_MonitoredApiId_CheckedAtUtc" ON "ApiLog" ("MonitoredApiId", "CheckedAtUtc");

CREATE UNIQUE INDEX "IX_MonitoredApi_Url_HttpMethod" ON "MonitoredApi" ("Url", "HttpMethod");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260406052453_InitialCreate', '8.0.25');

COMMIT;

START TRANSACTION;

CREATE TABLE "DataSource" (
    "Id" uniqueidentifier NOT NULL,
    "Name" nvarchar(200) NOT NULL,
    "Type" nvarchar(50) NOT NULL,
    "ConfigJson" nvarchar(max) NOT NULL,
    "IntervalSeconds" int NOT NULL DEFAULT 60,
    "IsActive" bit NOT NULL,
    "CreatedAtUtc" datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT "PK_DataSource" PRIMARY KEY ("Id")
);

CREATE TABLE "AlertRule" (
    "Id" uniqueidentifier NOT NULL,
    "DataSourceId" uniqueidentifier NOT NULL,
    "Name" nvarchar(200) NOT NULL,
    "FailureRateThresholdPercent" int NOT NULL,
    "LatencyThresholdMs" int NOT NULL,
    "EvaluationWindowMinutes" int NOT NULL,
    "IsActive" bit NOT NULL,
    "WebhookUrl" nvarchar(2000),
    "CreatedAtUtc" datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT "PK_AlertRule" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AlertRule_DataSource_DataSourceId" FOREIGN KEY ("DataSourceId") REFERENCES "DataSource" ("Id") ON DELETE CASCADE
);

CREATE TABLE "DataPoint" (
    "Id" uniqueidentifier NOT NULL,
    "DataSourceId" uniqueidentifier NOT NULL,
    "Method" nvarchar(20),
    "Endpoint" nvarchar(2000),
    "IsSuccess" bit NOT NULL,
    "StatusCode" int NOT NULL,
    "ResponseTimeMs" bigint NOT NULL,
    "ErrorMessage" nvarchar(2000),
    "CollectedAtUtc" datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT "PK_DataPoint" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DataPoint_DataSource_DataSourceId" FOREIGN KEY ("DataSourceId") REFERENCES "DataSource" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AlertEvent" (
    "Id" uniqueidentifier NOT NULL,
    "AlertRuleId" uniqueidentifier NOT NULL,
    "DataSourceId" uniqueidentifier NOT NULL,
    "Message" nvarchar(2000) NOT NULL,
    "TriggeredAtUtc" datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    "IsAcknowledged" bit NOT NULL,
    CONSTRAINT "PK_AlertEvent" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AlertEvent_AlertRule_AlertRuleId" FOREIGN KEY ("AlertRuleId") REFERENCES "AlertRule" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AlertEvent_DataSource_DataSourceId" FOREIGN KEY ("DataSourceId") REFERENCES "DataSource" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_AlertEvent_AlertRuleId" ON "AlertEvent" ("AlertRuleId");

CREATE INDEX "IX_AlertEvent_DataSourceId" ON "AlertEvent" ("DataSourceId");

CREATE INDEX "IX_AlertRule_DataSourceId" ON "AlertRule" ("DataSourceId");

CREATE INDEX "IX_DataPoint_DataSourceId_CollectedAtUtc" ON "DataPoint" ("DataSourceId", "CollectedAtUtc");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260406092143_Phase2Additions', '8.0.25');

COMMIT;

