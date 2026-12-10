namespace HMS.Domain.Enums;

/// <summary>
/// Defines the data type of a configurable platform or hospital setting.
/// </summary>
public enum SettingDataType
{
    String = 1,
    Integer = 2,
    Decimal = 3,
    Boolean = 4,
    Json = 5
}

/// <summary>
/// Defines the scope at which a feature flag applies.
/// </summary>
public enum FeatureScope
{
    Platform = 1,
    Hospital = 2,
    Branch = 3
}
