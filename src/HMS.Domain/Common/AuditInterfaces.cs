namespace HMS.Domain.Common;

/// <summary>
/// Contract for entities that track UTC creation and modification audit metadata.
/// </summary>
public interface IAuditableEntity
{
    DateTime CreatedAtUtc { get; set; }
    string? CreatedBy { get; set; }
    DateTime? UpdatedAtUtc { get; set; }
    string? UpdatedBy { get; set; }
}

/// <summary>
/// Contract for entities supporting non-destructive soft deletion.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAtUtc { get; set; }
    string? DeletedBy { get; set; }
}

/// <summary>
/// Contract for entities scoped to a specific hospital tenant.
/// </summary>
public interface IHasHospital
{
    Guid HospitalId { get; set; }
}

/// <summary>
/// Contract for entities scoped to a specific hospital branch.
/// </summary>
public interface IHasBranch : IHasHospital
{
    Guid BranchId { get; set; }
}

/// <summary>
/// Contract for entities scoped to a specific department.
/// </summary>
public interface IHasDepartment : IHasHospital
{
    Guid DepartmentId { get; set; }
}
