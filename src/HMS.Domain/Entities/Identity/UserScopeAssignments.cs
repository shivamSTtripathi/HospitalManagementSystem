using HMS.Domain.Common;

namespace HMS.Domain.Entities.Identity;

/// <summary>
/// Assigns a user to an authorized hospital scope. Foreign key to Hospitals table will be linked in Phase 3.
/// </summary>
public sealed class UserHospitalAssignment : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid HospitalId { get; set; }
    public string? HospitalCode { get; set; }
    public string? HospitalName { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    public AppUser User { get; set; } = null!;
}

/// <summary>
/// Assigns a user to an authorized branch within a hospital. Foreign key to Branches table will be linked in Phase 3.
/// </summary>
public sealed class UserBranchAssignment : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public string? BranchCode { get; set; }
    public string? BranchName { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    public AppUser User { get; set; } = null!;
}

/// <summary>
/// Assigns a user to an authorized department within a hospital/branch. Foreign key to Departments table will be linked in Phase 3.
/// </summary>
public sealed class UserDepartmentAssignment : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public string? DepartmentCode { get; set; }
    public string? DepartmentName { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    public AppUser User { get; set; } = null!;
}
