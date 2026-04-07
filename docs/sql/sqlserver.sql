IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [MonitoredApi] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Url] nvarchar(2000) NOT NULL,
    [HttpMethod] nvarchar(10) NOT NULL,
    [IntervalSeconds] int NOT NULL DEFAULT 60,
    [TimeoutSeconds] int NOT NULL DEFAULT 10,
    [IsActive] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_MonitoredApi] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [ApiLog] (
    [Id] uniqueidentifier NOT NULL,
    [MonitoredApiId] uniqueidentifier NOT NULL,
    [IsSuccess] bit NOT NULL,
    [StatusCode] int NOT NULL,
    [ResponseTimeMs] bigint NOT NULL,
    [ErrorMessage] nvarchar(2000) NULL,
    [CheckedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ApiLog] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ApiLog_MonitoredApi_MonitoredApiId] FOREIGN KEY ([MonitoredApiId]) REFERENCES [MonitoredApi] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_ApiLog_MonitoredApiId_CheckedAtUtc] ON [ApiLog] ([MonitoredApiId], [CheckedAtUtc]);
GO

CREATE UNIQUE INDEX [IX_MonitoredApi_Url_HttpMethod] ON [MonitoredApi] ([Url], [HttpMethod]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260406052453_InitialCreate', N'8.0.25');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [DataSource] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Type] nvarchar(50) NOT NULL,
    [ConfigJson] nvarchar(max) NOT NULL,
    [IntervalSeconds] int NOT NULL DEFAULT 60,
    [IsActive] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_DataSource] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AlertRule] (
    [Id] uniqueidentifier NOT NULL,
    [DataSourceId] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [FailureRateThresholdPercent] int NOT NULL,
    [LatencyThresholdMs] int NOT NULL,
    [EvaluationWindowMinutes] int NOT NULL,
    [IsActive] bit NOT NULL,
    [WebhookUrl] nvarchar(2000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_AlertRule] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AlertRule_DataSource_DataSourceId] FOREIGN KEY ([DataSourceId]) REFERENCES [DataSource] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [DataPoint] (
    [Id] uniqueidentifier NOT NULL,
    [DataSourceId] uniqueidentifier NOT NULL,
    [Method] nvarchar(20) NULL,
    [Endpoint] nvarchar(2000) NULL,
    [IsSuccess] bit NOT NULL,
    [StatusCode] int NOT NULL,
    [ResponseTimeMs] bigint NOT NULL,
    [ErrorMessage] nvarchar(2000) NULL,
    [CollectedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_DataPoint] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DataPoint_DataSource_DataSourceId] FOREIGN KEY ([DataSourceId]) REFERENCES [DataSource] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AlertEvent] (
    [Id] uniqueidentifier NOT NULL,
    [AlertRuleId] uniqueidentifier NOT NULL,
    [DataSourceId] uniqueidentifier NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    [TriggeredAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    [IsAcknowledged] bit NOT NULL,
    CONSTRAINT [PK_AlertEvent] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AlertEvent_AlertRule_AlertRuleId] FOREIGN KEY ([AlertRuleId]) REFERENCES [AlertRule] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AlertEvent_DataSource_DataSourceId] FOREIGN KEY ([DataSourceId]) REFERENCES [DataSource] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AlertEvent_AlertRuleId] ON [AlertEvent] ([AlertRuleId]);
GO

CREATE INDEX [IX_AlertEvent_DataSourceId] ON [AlertEvent] ([DataSourceId]);
GO

CREATE INDEX [IX_AlertRule_DataSourceId] ON [AlertRule] ([DataSourceId]);
GO

CREATE INDEX [IX_DataPoint_DataSourceId_CollectedAtUtc] ON [DataPoint] ([DataSourceId], [CollectedAtUtc]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260406092143_Phase2Additions', N'8.0.25');
GO

COMMIT;
GO

