using HMS.Domain.Common;

namespace HMS.Domain.Entities.MasterData;

/// <summary>
/// Configurable master data category (e.g., HOSPITAL_TYPE, BLOOD_GROUP, DOCTOR_SPECIALIZATION).
/// </summary>
public sealed class MasterDataCategory : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemCategory { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<MasterDataValue> Values { get; set; } = [];
}

/// <summary>
/// Configurable master data value stored in SQL Server; supports global and hospital-specific values.
/// </summary>
public sealed class MasterDataValue : AuditableEntity
{
    public Guid CategoryId { get; set; }
    public Guid? HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsSystemValue { get; set; }
    public bool IsActive { get; set; } = true;

    public MasterDataCategory Category { get; set; } = null!;
}

/// <summary>
/// Transactional sequence counter for hospital-scoped registration, appointment, OPD, and queue numbering.
/// </summary>
public sealed class NumberSequence : AuditableEntity
{
    public Guid HospitalId { get; set; }
    public string SequenceType { get; set; } = string.Empty;
    public string ScopeKey { get; set; } = string.Empty;
    public string Prefix { get; set; } = string.Empty;
    public long CurrentValue { get; set; }
}
