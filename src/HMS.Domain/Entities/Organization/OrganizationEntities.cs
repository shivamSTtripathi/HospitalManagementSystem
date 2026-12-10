using HMS.Domain.Common;
using HMS.Domain.Entities.Staff;

namespace HMS.Domain.Entities.Organization;

/// <summary>
/// Top-level hospital entity supporting multi-hospital and multi-branch operation.
/// </summary>
public sealed class Hospital : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string? LicenseNumber { get; set; }
    public string HospitalType { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
    public string Country { get; set; } = "India";
    public string ContactNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string TimeZoneId { get; set; } = "Asia/Kolkata";
    public string CurrencyCode { get; set; } = "INR";
    public bool IsActive { get; set; } = true;

    public ICollection<HospitalBranch> Branches { get; set; } = [];
    public ICollection<Department> Departments { get; set; } = [];
}

/// <summary>
/// Physical hospital branch belonging to a single parent Hospital.
/// </summary>
public sealed class HospitalBranch : HospitalScopedEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
    public string Country { get; set; } = "India";
    public string ContactNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsMainBranch { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public ICollection<Department> Departments { get; set; } = [];
}

/// <summary>
/// Clinical or operational department scoped to a hospital and optionally a specific branch.
/// </summary>
public sealed class Department : HospitalScopedEntity
{
    public Guid? BranchId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DepartmentHeadName { get; set; }
    public string? ContactNumber { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch? Branch { get; set; }
    public ICollection<DoctorDepartment> DoctorDepartments { get; set; } = [];
}
