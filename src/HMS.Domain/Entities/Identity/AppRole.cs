using HMS.Domain.Common;
using HMS.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace HMS.Domain.Entities.Identity;

/// <summary>
/// Database-driven role entity supporting both mandatory system roles and custom hospital roles.
/// </summary>
public sealed class AppRole : IdentityRole<Guid>, IAuditableEntity, ISoftDeletable
{
    public AppRole()
    {
        Id = Guid.CreateVersion7();
    }

    public string? Description { get; set; }
    public RoleCategory Category { get; set; } = RoleCategory.HospitalOperations;
    public bool IsSystemRole { get; set; }
    public bool IsPlatformRole { get; set; }
    public Guid? HospitalId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public ICollection<AppUserRole> UserRoles { get; set; } = [];
    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}

/// <summary>
/// Join entity linking users to roles with assignment audit metadata and optional hospital scope.
/// </summary>
public sealed class AppUserRole : IdentityUserRole<Guid>
{
    public Guid? HospitalId { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    public AppUser User { get; set; } = null!;
    public AppRole Role { get; set; } = null!;
}
