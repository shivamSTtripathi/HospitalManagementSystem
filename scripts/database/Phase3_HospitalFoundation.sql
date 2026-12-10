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

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [ActorUserId] uniqueidentifier NULL,
        [ActorUserName] nvarchar(256) NULL,
        [ActorRoles] nvarchar(500) NULL,
        [HospitalId] uniqueidentifier NULL,
        [BranchId] uniqueidentifier NULL,
        [Module] nvarchar(100) NOT NULL,
        [Action] nvarchar(100) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(128) NULL,
        [Description] nvarchar(1000) NOT NULL,
        [Status] int NOT NULL,
        [OldValuesJson] nvarchar(max) NULL,
        [NewValuesJson] nvarchar(max) NULL,
        [IpAddress] nvarchar(64) NULL,
        [TraceId] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [AuthenticationLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NULL,
        [UserNameAttempted] nvarchar(256) NULL,
        [EventType] int NOT NULL,
        [PortalType] int NULL,
        [IsSuccess] bit NOT NULL,
        [FailureReason] nvarchar(500) NULL,
        [IpAddress] nvarchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [TraceId] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AuthenticationLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [PermissionGroups] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(100) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [DisplayOrder] int NOT NULL,
        [Description] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PermissionGroups] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [Roles] (
        [Id] uniqueidentifier NOT NULL,
        [Description] nvarchar(500) NULL,
        [Category] int NOT NULL,
        [IsSystemRole] bit NOT NULL,
        [IsPlatformRole] bit NOT NULL,
        [HospitalId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [EmployeeCode] nvarchar(50) NULL,
        [UserCategory] int NOT NULL,
        [IsActive] bit NOT NULL,
        [MustChangePassword] bit NOT NULL,
        [LastLoginAtUtc] datetime2 NULL,
        [LastLoginIp] nvarchar(64) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [Permissions] (
        [Id] uniqueidentifier NOT NULL,
        [PermissionGroupId] uniqueidentifier NOT NULL,
        [Code] nvarchar(150) NOT NULL,
        [Module] nvarchar(80) NOT NULL,
        [Resource] nvarchar(80) NOT NULL,
        [Action] nvarchar(80) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsSystemPermission] bit NOT NULL,
        [IsPlatformOnly] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Permissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Permissions_PermissionGroups_PermissionGroupId] FOREIGN KEY ([PermissionGroupId]) REFERENCES [PermissionGroups] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [RoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_RoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RoleClaims_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [FamilyId] uniqueidentifier NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByIp] nvarchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [RevokedAtUtc] datetime2 NULL,
        [RevokedByIp] nvarchar(64) NULL,
        [ReplacedByTokenHash] nvarchar(128) NULL,
        [RevokedReason] nvarchar(256) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserBranchAssignments] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [BranchCode] nvarchar(50) NULL,
        [BranchName] nvarchar(200) NULL,
        [IsPrimary] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserBranchAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserBranchAssignments_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_UserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserClaims_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserDepartmentAssignments] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [DepartmentCode] nvarchar(50) NULL,
        [DepartmentName] nvarchar(200) NULL,
        [IsPrimary] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserDepartmentAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserDepartmentAssignments_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserHospitalAssignments] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        [HospitalCode] nvarchar(50) NULL,
        [HospitalName] nvarchar(200) NULL,
        [IsPrimary] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserHospitalAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserHospitalAssignments_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_UserLogins_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        [HospitalId] uniqueidentifier NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedBy] nvarchar(128) NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_UserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_UserTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [RolePermissions] (
        [Id] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        [PermissionId] uniqueidentifier NOT NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedBy] nvarchar(128) NULL,
        CONSTRAINT [PK_RolePermissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RolePermissions_Permissions_PermissionId] FOREIGN KEY ([PermissionId]) REFERENCES [Permissions] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_RolePermissions_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE TABLE [UserPermissions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [PermissionId] uniqueidentifier NOT NULL,
        [IsGranted] bit NOT NULL,
        [HospitalId] uniqueidentifier NULL,
        [Reason] nvarchar(500) NULL,
        [ExpiresAtUtc] datetime2 NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedBy] nvarchar(128) NULL,
        CONSTRAINT [PK_UserPermissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserPermissions_Permissions_PermissionId] FOREIGN KEY ([PermissionId]) REFERENCES [Permissions] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserPermissions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Action] ON [AuditLogs] ([Action]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_ActorUserId] ON [AuditLogs] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_CreatedAtUtc] ON [AuditLogs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_HospitalId] ON [AuditLogs] ([HospitalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Module] ON [AuditLogs] ([Module]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Status] ON [AuditLogs] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuthenticationLogs_CreatedAtUtc] ON [AuthenticationLogs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuthenticationLogs_EventType] ON [AuthenticationLogs] ([EventType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuthenticationLogs_IsSuccess] ON [AuthenticationLogs] ([IsSuccess]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_AuthenticationLogs_UserId] ON [AuthenticationLogs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PermissionGroups_Code] ON [PermissionGroups] ([Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Permissions_Code] ON [Permissions] ([Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_Permissions_Module] ON [Permissions] ([Module]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_Permissions_PermissionGroupId] ON [Permissions] ([PermissionGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_ExpiresAtUtc] ON [RefreshTokens] ([ExpiresAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_FamilyId] ON [RefreshTokens] ([FamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_RoleClaims_RoleId] ON [RoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_RolePermissions_PermissionId] ON [RolePermissions] ([PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RolePermissions_RoleId_PermissionId] ON [RolePermissions] ([RoleId], [PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_Roles_Category] ON [Roles] ([Category]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_Roles_HospitalId] ON [Roles] ([HospitalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_Roles_IsSystemRole] ON [Roles] ([IsSystemRole]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [Roles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserBranchAssignments_BranchId] ON [UserBranchAssignments] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserBranchAssignments_HospitalId] ON [UserBranchAssignments] ([HospitalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserBranchAssignments_UserId_BranchId] ON [UserBranchAssignments] ([UserId], [BranchId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserClaims_UserId] ON [UserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserDepartmentAssignments_DepartmentId] ON [UserDepartmentAssignments] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserDepartmentAssignments_HospitalId] ON [UserDepartmentAssignments] ([HospitalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserDepartmentAssignments_UserId_DepartmentId] ON [UserDepartmentAssignments] ([UserId], [DepartmentId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserHospitalAssignments_HospitalId] ON [UserHospitalAssignments] ([HospitalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserHospitalAssignments_UserId_HospitalId] ON [UserHospitalAssignments] ([UserId], [HospitalId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserLogins_UserId] ON [UserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserPermissions_PermissionId] ON [UserPermissions] ([PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserPermissions_UserId_PermissionId_HospitalId] ON [UserPermissions] ([UserId], [PermissionId], [HospitalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [UserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [Users] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Users_EmployeeCode] ON [Users] ([EmployeeCode]) WHERE [EmployeeCode] IS NOT NULL AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_Users_IsActive] ON [Users] ([IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    CREATE INDEX [IX_Users_UserCategory] ON [Users] ([UserCategory]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [Users] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210080642_Phase2_IdentityAndRbac'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210080642_Phase2_IdentityAndRbac', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [Hospitals] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [RegistrationNumber] nvarchar(100) NULL,
        [LicenseNumber] nvarchar(100) NULL,
        [HospitalType] nvarchar(80) NOT NULL,
        [AddressLine1] nvarchar(250) NOT NULL,
        [AddressLine2] nvarchar(250) NULL,
        [City] nvarchar(100) NOT NULL,
        [State] nvarchar(100) NOT NULL,
        [PinCode] nvarchar(20) NOT NULL,
        [Country] nvarchar(100) NOT NULL,
        [ContactNumber] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Website] nvarchar(256) NULL,
        [TimeZoneId] nvarchar(80) NOT NULL,
        [CurrencyCode] nvarchar(10) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Hospitals] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [MasterDataCategories] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(80) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsSystemCategory] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MasterDataCategories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [NumberSequences] (
        [Id] uniqueidentifier NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        [SequenceType] nvarchar(50) NOT NULL,
        [ScopeKey] nvarchar(80) NOT NULL,
        [Prefix] nvarchar(40) NOT NULL,
        [CurrentValue] bigint NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_NumberSequences] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [HospitalBranches] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [AddressLine1] nvarchar(250) NOT NULL,
        [AddressLine2] nvarchar(250) NULL,
        [City] nvarchar(100) NOT NULL,
        [State] nvarchar(100) NOT NULL,
        [PinCode] nvarchar(20) NOT NULL,
        [Country] nvarchar(100) NOT NULL,
        [ContactNumber] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [IsMainBranch] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_HospitalBranches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HospitalBranches_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [MasterDataValues] (
        [Id] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [HospitalId] uniqueidentifier NULL,
        [Code] nvarchar(80) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [DisplayOrder] int NOT NULL,
        [IsSystemValue] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MasterDataValues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MasterDataValues_MasterDataCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [MasterDataCategories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [Departments] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [Name] nvarchar(150) NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Description] nvarchar(500) NULL,
        [DepartmentHeadName] nvarchar(150) NULL,
        [ContactNumber] nvarchar(30) NULL,
        [Email] nvarchar(256) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Departments_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Departments_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [Doctors] (
        [Id] uniqueidentifier NOT NULL,
        [PrimaryBranchId] uniqueidentifier NULL,
        [UserId] uniqueidentifier NULL,
        [DoctorCode] nvarchar(40) NOT NULL,
        [EmployeeCode] nvarchar(50) NULL,
        [FullName] nvarchar(200) NOT NULL,
        [Gender] nvarchar(30) NULL,
        [DateOfBirth] date NULL,
        [ContactNumber] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [MedicalRegistrationNumber] nvarchar(100) NOT NULL,
        [Qualification] nvarchar(250) NOT NULL,
        [Specialization] nvarchar(150) NOT NULL,
        [ExperienceYears] int NOT NULL,
        [ConsultationFee] decimal(18,2) NOT NULL,
        [DefaultSlotDurationMinutes] int NOT NULL,
        [Bio] nvarchar(1000) NULL,
        [EmploymentStatus] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Doctors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Doctors_HospitalBranches_PrimaryBranchId] FOREIGN KEY ([PrimaryBranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Doctors_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [Patients] (
        [Id] uniqueidentifier NOT NULL,
        [RegisteredBranchId] uniqueidentifier NULL,
        [UserId] uniqueidentifier NULL,
        [RegistrationNumber] nvarchar(50) NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [DateOfBirth] date NULL,
        [AgeYears] int NULL,
        [Gender] nvarchar(30) NOT NULL,
        [BloodGroup] nvarchar(20) NULL,
        [ContactNumber] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NULL,
        [PatientType] nvarchar(60) NOT NULL,
        [RegistrationSource] nvarchar(60) NOT NULL,
        [RegisteredAtUtc] datetime2 NOT NULL,
        [AdministrativeNotes] nvarchar(1000) NULL,
        [PrivacyConsentAccepted] bit NOT NULL,
        [ConsentCapturedAtUtc] datetime2 NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Patients] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Patients_HospitalBranches_RegisteredBranchId] FOREIGN KEY ([RegisteredBranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Patients_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [Staff] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [DepartmentId] uniqueidentifier NULL,
        [UserId] uniqueidentifier NULL,
        [StaffCode] nvarchar(40) NOT NULL,
        [EmployeeCode] nvarchar(50) NULL,
        [FullName] nvarchar(200) NOT NULL,
        [ContactNumber] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Designation] nvarchar(120) NOT NULL,
        [StaffCategory] nvarchar(80) NOT NULL,
        [JoiningDate] date NOT NULL,
        [EmploymentStatus] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Staff] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Staff_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Staff_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Staff_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [DoctorDepartments] (
        [Id] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [IsPrimary] bit NOT NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedBy] nvarchar(128) NULL,
        CONSTRAINT [PK_DoctorDepartments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DoctorDepartments_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DoctorDepartments_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_DoctorDepartments_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [PatientAddresses] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [AddressType] nvarchar(40) NOT NULL,
        [AddressLine1] nvarchar(250) NOT NULL,
        [AddressLine2] nvarchar(250) NULL,
        [City] nvarchar(100) NOT NULL,
        [State] nvarchar(100) NOT NULL,
        [PinCode] nvarchar(20) NOT NULL,
        [Country] nvarchar(100) NOT NULL,
        [IsPrimary] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PatientAddresses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientAddresses_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [PatientContacts] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ContactPersonName] nvarchar(200) NOT NULL,
        [Relationship] nvarchar(60) NOT NULL,
        [ContactNumber] nvarchar(30) NOT NULL,
        [AlternateNumber] nvarchar(30) NULL,
        [IsEmergencyContact] bit NOT NULL,
        [IsPrimary] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PatientContacts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientContacts_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE TABLE [PatientDuplicateReviews] (
        [Id] uniqueidentifier NOT NULL,
        [PrimaryPatientId] uniqueidentifier NOT NULL,
        [CandidatePatientId] uniqueidentifier NOT NULL,
        [MatchReason] nvarchar(300) NOT NULL,
        [Status] int NOT NULL,
        [ReviewNotes] nvarchar(1000) NULL,
        [ReviewedBy] nvarchar(128) NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PatientDuplicateReviews] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientDuplicateReviews_Patients_CandidatePatientId] FOREIGN KEY ([CandidatePatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientDuplicateReviews_Patients_PrimaryPatientId] FOREIGN KEY ([PrimaryPatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Departments_BranchId] ON [Departments] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Departments_HospitalId_BranchId_Code] ON [Departments] ([HospitalId], [BranchId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_DoctorDepartments_BranchId] ON [DoctorDepartments] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_DoctorDepartments_DepartmentId] ON [DoctorDepartments] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DoctorDepartments_DoctorId_DepartmentId] ON [DoctorDepartments] ([DoctorId], [DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Doctors_HospitalId_DoctorCode] ON [Doctors] ([HospitalId], [DoctorCode]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Doctors_HospitalId_MedicalRegistrationNumber] ON [Doctors] ([HospitalId], [MedicalRegistrationNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Doctors_HospitalId_UserId] ON [Doctors] ([HospitalId], [UserId]) WHERE [UserId] IS NOT NULL AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Doctors_PrimaryBranchId] ON [Doctors] ([PrimaryBranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_HospitalBranches_HospitalId_Code] ON [HospitalBranches] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Hospitals_City] ON [Hospitals] ([City]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Hospitals_Code] ON [Hospitals] ([Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Hospitals_IsActive] ON [Hospitals] ([IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MasterDataCategories_Code] ON [MasterDataCategories] ([Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_MasterDataValues_CategoryId_HospitalId_Code] ON [MasterDataValues] ([CategoryId], [HospitalId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_NumberSequences_HospitalId_SequenceType_ScopeKey] ON [NumberSequences] ([HospitalId], [SequenceType], [ScopeKey]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_PatientAddresses_PatientId] ON [PatientAddresses] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_PatientContacts_PatientId] ON [PatientContacts] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_PatientDuplicateReviews_CandidatePatientId] ON [PatientDuplicateReviews] ([CandidatePatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_PatientDuplicateReviews_HospitalId_Status] ON [PatientDuplicateReviews] ([HospitalId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_PatientDuplicateReviews_PrimaryPatientId] ON [PatientDuplicateReviews] ([PrimaryPatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Patients_HospitalId_ContactNumber] ON [Patients] ([HospitalId], [ContactNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Patients_HospitalId_FullName] ON [Patients] ([HospitalId], [FullName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Patients_HospitalId_RegistrationNumber] ON [Patients] ([HospitalId], [RegistrationNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Patients_RegisteredBranchId] ON [Patients] ([RegisteredBranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Staff_BranchId] ON [Staff] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    CREATE INDEX [IX_Staff_DepartmentId] ON [Staff] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Staff_HospitalId_StaffCode] ON [Staff] ([HospitalId], [StaffCode]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Staff_HospitalId_UserId] ON [Staff] ([HospitalId], [UserId]) WHERE [UserId] IS NOT NULL AND [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210094748_Phase3_HospitalFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210094748_Phase3_HospitalFoundation', N'10.0.16');
END;

COMMIT;
GO

