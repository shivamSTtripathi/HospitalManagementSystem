using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Staff;

/// <summary>
/// Registered medical doctor profile scoped to a hospital and optional linked login account.
/// </summary>
public sealed class Doctor : HospitalScopedEntity
{
    public Guid? PrimaryBranchId { get; set; }
    public Guid? UserId { get; set; }
    public string DoctorCode { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string ContactNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MedicalRegistrationNumber { get; set; } = string.Empty;
    public string Qualification { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public decimal ConsultationFee { get; set; }
    public int DefaultSlotDurationMinutes { get; set; } = 15;
    public string? Bio { get; set; }
    public StaffEmploymentStatus EmploymentStatus { get; set; } = StaffEmploymentStatus.Active;
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch? PrimaryBranch { get; set; }
    public ICollection<DoctorDepartment> DoctorDepartments { get; set; } = [];
}

/// <summary>
/// Maps a doctor to one or more authorized hospital departments/branches.
/// </summary>
public sealed class DoctorDepartment : BaseEntity
{
    public Guid DoctorId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid? BranchId { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    public Doctor Doctor { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public HospitalBranch? Branch { get; set; }
}

/// <summary>
/// Non-doctor or allied hospital staff profile optionally linked to an existing AppUser account.
/// </summary>
public sealed class StaffMember : HospitalScopedEntity
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? UserId { get; set; }
    public string StaffCode { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string StaffCategory { get; set; } = string.Empty;
    public DateOnly JoiningDate { get; set; }
    public StaffEmploymentStatus EmploymentStatus { get; set; } = StaffEmploymentStatus.Active;
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch? Branch { get; set; }
    public Department? Department { get; set; }
}
