using HMS.Domain.Common;
using HMS.Domain.Enums;
using HMS.Domain.Exceptions;

namespace HMS.Domain.Entities;

/// <summary>
/// Platform or hospital feature toggle controlling optional capabilities.
/// </summary>
public sealed class FeatureFlag : AuditableEntity
{
    private FeatureFlag() { }

    public FeatureFlag(string code, string name, bool isEnabled, FeatureScope scope = FeatureScope.Platform, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Feature flag code is required.", "INVALID_FEATURE_CODE");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Feature flag name is required.", "INVALID_FEATURE_NAME");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        IsEnabled = isEnabled;
        Scope = scope;
        Description = description?.Trim();
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; }
    public FeatureScope Scope { get; private set; } = FeatureScope.Platform;
    public string? Description { get; private set; }

    public void SetEnabled(bool enabled) => IsEnabled = enabled;
}
