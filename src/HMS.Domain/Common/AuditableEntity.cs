namespace HMS.Domain.Common;

/// <summary>
/// Base class for entities that require full audit tracking, soft deletion, and optimistic concurrency.
/// </summary>
public abstract class AuditableEntity : BaseEntity, IAuditableEntity, ISoftDeletable
{
    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// Base class for hospital-scoped auditable entities.
/// </summary>
public abstract class HospitalScopedEntity : AuditableEntity, IHasHospital
{
    public Guid HospitalId { get; set; }
}
