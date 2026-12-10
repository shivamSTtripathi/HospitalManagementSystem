using HMS.Application.DTOs;

namespace HMS.Web.Models;

public sealed class FoundationStatusViewModel
{
    public required string EnvironmentName { get; init; }
    public required DateTime CheckedAtUtc { get; init; }
    public required DatabaseHealthDto Database { get; init; }
    public required IReadOnlyList<SystemSettingDto> PlatformSettings { get; init; }
    public required IReadOnlyList<FeatureFlagDto> FeatureFlags { get; init; }
}

public sealed class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
