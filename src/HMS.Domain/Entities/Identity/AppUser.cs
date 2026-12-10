using HMS.Domain.Common;
using HMS.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace HMS.Domain.Entities.Identity;

/// <summary>
/// Application user identity account supporting platform, hospital admin, staff, and patient portals.
/// </summary>
public sealed class AppUser : IdentityUser<Guid>, IAuditableEntity, ISoftDeletable
{
    public AppUser()
    {
        Id = Guid.CreateVersion7();
    }

    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public UserPortalType UserCategory { get; set; } = UserPortalType.Staff;
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
    public string? LastLoginIp { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public ICollection<AppUserRole> UserRoles { get; set; } = [];
    public ICollection<UserPermission> UserPermissions { get; set; } = [];
    public ICollection<UserHospitalAssignment> HospitalAssignments { get; set; } = [];
    public ICollection<UserBranchAssignment> BranchAssignments { get; set; } = [];
    public ICollection<UserDepartmentAssignment> DepartmentAssignments { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}
