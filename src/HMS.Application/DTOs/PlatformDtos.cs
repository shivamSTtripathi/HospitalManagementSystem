using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

public sealed record SystemSettingDto(
    Guid Id,
    string Key,
    string Value,
    string Category,
    SettingDataType DataType,
    string? Description,
    bool IsSensitive,
    bool IsEditable,
    DateTime? UpdatedAtUtc);

public sealed record CreateSystemSettingRequest(
    string Key,
    string Value,
    string Category,
    SettingDataType DataType = SettingDataType.String,
    string? Description = null,
    bool IsSensitive = false,
    bool IsEditable = true);

public sealed record UpdateSystemSettingRequest(
    string Value,
    string? Description = null);

public sealed record FeatureFlagDto(
    Guid Id,
    string Code,
    string Name,
    bool IsEnabled,
    FeatureScope Scope,
    string? Description);

public sealed record DatabaseHealthDto(
    bool CanConnect,
    string DatabaseName,
    string ServerVersion,
    int AppliedMigrationsCount,
    int PendingMigrationsCount,
    long LatencyMilliseconds,
    string? ErrorMessage);

public sealed record PlatformStatusDto(
    string ApplicationName,
    string Environment,
    string Version,
    DateTime UtcNow,
    DatabaseHealthDto Database);
