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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    CREATE TABLE [ErrorLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [TraceId] nvarchar(128) NOT NULL,
        [RequestPath] nvarchar(512) NULL,
        [HttpMethod] nvarchar(16) NULL,
        [StatusCode] int NOT NULL,
        [ExceptionType] nvarchar(256) NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        [StackTrace] nvarchar(max) NULL,
        [UserId] nvarchar(128) NULL,
        [IpAddress] nvarchar(64) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ErrorLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    CREATE TABLE [FeatureFlags] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(100) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [IsEnabled] bit NOT NULL,
        [Scope] int NOT NULL,
        [Description] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_FeatureFlags] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    CREATE TABLE [SystemSettings] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(150) NOT NULL,
        [Value] nvarchar(4000) NOT NULL,
        [Category] nvarchar(100) NOT NULL,
        [DataType] int NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsSensitive] bit NOT NULL,
        [IsEditable] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_ErrorLogs_CreatedAtUtc] ON [ErrorLogs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_ErrorLogs_TraceId] ON [ErrorLogs] ([TraceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FeatureFlags_Code] ON [FeatureFlags] ([Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_SystemSettings_Category] ON [SystemSettings] ([Category]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SystemSettings_Key] ON [SystemSettings] ([Key]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210074256_InitialFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210074256_InitialFoundation', N'10.0.16');
END;

COMMIT;
GO

