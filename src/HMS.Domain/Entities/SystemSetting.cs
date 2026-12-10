using HMS.Domain.Common;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities;

/// <summary>
/// Platform-wide configuration entry persisted in SQL Server.
/// </summary>
public sealed class SystemSetting : AuditableEntity
{
    private SystemSetting() { }

    public SystemSetting(
        string key,
        string value,
        string category,
        SettingDataType dataType = SettingDataType.String,
        string? description = null,
        bool isSensitive = false,
        bool isEditable = true)
    {
        SetKey(key);
        SetValue(value);
        Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        DataType = dataType;
        Description = description?.Trim();
        IsSensitive = isSensitive;
        IsEditable = isEditable;
    }

    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public string Category { get; private set; } = "General";
    public SettingDataType DataType { get; private set; } = SettingDataType.String;
    public string? Description { get; private set; }
    public bool IsSensitive { get; private set; }
    public bool IsEditable { get; private set; } = true;

    public void UpdateValue(string value, string? description = null)
    {
        if (!IsEditable)
        {
            throw new Exceptions.DomainException(
                $"System setting '{Key}' is read-only and cannot be modified.",
                "SETTING_READ_ONLY");
        }

        SetValue(value);
        if (description is not null)
        {
            Description = description.Trim();
        }
    }

    private void SetKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new Exceptions.DomainException("Setting key cannot be empty.", "INVALID_SETTING_KEY");
        }

        Key = key.Trim();
    }

    private void SetValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value.Trim();
    }
}
