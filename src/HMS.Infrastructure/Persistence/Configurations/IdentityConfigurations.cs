using HMS.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.FullName).IsRequired().HasMaxLength(200);
        builder.Property(u => u.EmployeeCode).HasMaxLength(50);
        builder.Property(u => u.LastLoginIp).HasMaxLength(64);
        builder.Property(u => u.CreatedBy).HasMaxLength(128);
        builder.Property(u => u.UpdatedBy).HasMaxLength(128);
        builder.Property(u => u.DeletedBy).HasMaxLength(128);
        builder.Property(u => u.RowVersion).IsRowVersion();

        builder.HasIndex(u => u.UserCategory);
        builder.HasIndex(u => u.IsActive);
        builder.HasIndex(u => u.EmployeeCode)
            .IsUnique()
            .HasFilter("[EmployeeCode] IS NOT NULL AND [IsDeleted] = 0");
    }
}

public sealed class AppRoleConfiguration : IEntityTypeConfiguration<AppRole>
{
    public void Configure(EntityTypeBuilder<AppRole> builder)
    {
        builder.Property(r => r.Description).HasMaxLength(500);
        builder.Property(r => r.CreatedBy).HasMaxLength(128);
        builder.Property(r => r.UpdatedBy).HasMaxLength(128);
        builder.Property(r => r.DeletedBy).HasMaxLength(128);
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => r.Category);
        builder.HasIndex(r => r.IsSystemRole);
        builder.HasIndex(r => r.HospitalId);
    }
}

public sealed class AppUserRoleConfiguration : IEntityTypeConfiguration<AppUserRole>
{
    public void Configure(EntityTypeBuilder<AppUserRole> builder)
    {
        builder.Property(ur => ur.AssignedBy).HasMaxLength(128);

        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PermissionGroupConfiguration : IEntityTypeConfiguration<PermissionGroup>
{
    public void Configure(EntityTypeBuilder<PermissionGroup> builder)
    {
        builder.ToTable("PermissionGroups");
        builder.HasKey(g => g.Id);

        builder.Property(g => g.Code).IsRequired().HasMaxLength(100);
        builder.HasIndex(g => g.Code).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.Property(g => g.Name).IsRequired().HasMaxLength(150);
        builder.Property(g => g.Description).HasMaxLength(500);
        builder.Property(g => g.CreatedBy).HasMaxLength(128);
        builder.Property(g => g.UpdatedBy).HasMaxLength(128);
        builder.Property(g => g.DeletedBy).HasMaxLength(128);
        builder.Property(g => g.RowVersion).IsRowVersion();
    }
}

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code).IsRequired().HasMaxLength(150);
        builder.HasIndex(p => p.Code).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.Property(p => p.Module).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Resource).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Action).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => p.Module);

        builder.HasOne(p => p.PermissionGroup)
            .WithMany(g => g.Permissions)
            .HasForeignKey(p => p.PermissionGroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions");
        builder.HasKey(rp => rp.Id);

        builder.HasIndex(rp => new { rp.RoleId, rp.PermissionId }).IsUnique();
        builder.Property(rp => rp.AssignedBy).HasMaxLength(128);

        builder.HasOne(rp => rp.Role)
            .WithMany(r => r.RolePermissions)
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserPermissionConfiguration : IEntityTypeConfiguration<UserPermission>
{
    public void Configure(EntityTypeBuilder<UserPermission> builder)
    {
        builder.ToTable("UserPermissions");
        builder.HasKey(up => up.Id);

        builder.HasIndex(up => new { up.UserId, up.PermissionId, up.HospitalId });
        builder.Property(up => up.Reason).HasMaxLength(500);
        builder.Property(up => up.AssignedBy).HasMaxLength(128);

        builder.HasOne(up => up.User)
            .WithMany(u => u.UserPermissions)
            .HasForeignKey(up => up.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(up => up.Permission)
            .WithMany(p => p.UserPermissions)
            .HasForeignKey(up => up.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserHospitalAssignmentConfiguration : IEntityTypeConfiguration<UserHospitalAssignment>
{
    public void Configure(EntityTypeBuilder<UserHospitalAssignment> builder)
    {
        builder.ToTable("UserHospitalAssignments");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.UserId, x.HospitalId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.HospitalId);

        builder.Property(x => x.HospitalCode).HasMaxLength(50);
        builder.Property(x => x.HospitalName).HasMaxLength(200);
        builder.Property(x => x.AssignedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.User)
            .WithMany(u => u.HospitalAssignments)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserBranchAssignmentConfiguration : IEntityTypeConfiguration<UserBranchAssignment>
{
    public void Configure(EntityTypeBuilder<UserBranchAssignment> builder)
    {
        builder.ToTable("UserBranchAssignments");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.UserId, x.BranchId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.HospitalId);
        builder.HasIndex(x => x.BranchId);

        builder.Property(x => x.BranchCode).HasMaxLength(50);
        builder.Property(x => x.BranchName).HasMaxLength(200);
        builder.Property(x => x.AssignedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.User)
            .WithMany(u => u.BranchAssignments)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserDepartmentAssignmentConfiguration : IEntityTypeConfiguration<UserDepartmentAssignment>
{
    public void Configure(EntityTypeBuilder<UserDepartmentAssignment> builder)
    {
        builder.ToTable("UserDepartmentAssignments");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.UserId, x.DepartmentId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.HospitalId);
        builder.HasIndex(x => x.DepartmentId);

        builder.Property(x => x.DepartmentCode).HasMaxLength(50);
        builder.Property(x => x.DepartmentName).HasMaxLength(200);
        builder.Property(x => x.AssignedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.User)
            .WithMany(u => u.DepartmentAssignments)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.FamilyId);
        builder.HasIndex(x => x.ExpiresAtUtc);

        builder.Property(x => x.CreatedByIp).HasMaxLength(64);
        builder.Property(x => x.RevokedByIp).HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasMaxLength(512);
        builder.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
        builder.Property(x => x.RevokedReason).HasMaxLength(256);

        builder.HasOne(x => x.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AuthenticationLogConfiguration : IEntityTypeConfiguration<AuthenticationLog>
{
    public void Configure(EntityTypeBuilder<AuthenticationLog> builder)
    {
        builder.ToTable("AuthenticationLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();

        builder.Property(x => x.UserNameAttempted).HasMaxLength(256);
        builder.Property(x => x.FailureReason).HasMaxLength(500);
        builder.Property(x => x.IpAddress).HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasMaxLength(512);
        builder.Property(x => x.TraceId).HasMaxLength(128);

        builder.HasIndex(x => x.CreatedAtUtc);
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.EventType);
        builder.HasIndex(x => x.IsSuccess);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();

        builder.Property(x => x.ActorUserName).HasMaxLength(256);
        builder.Property(x => x.ActorRoles).HasMaxLength(500);
        builder.Property(x => x.Module).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(100);
        builder.Property(x => x.EntityType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.EntityId).HasMaxLength(128);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.IpAddress).HasMaxLength(64);
        builder.Property(x => x.TraceId).HasMaxLength(128);

        builder.HasIndex(x => x.CreatedAtUtc);
        builder.HasIndex(x => x.ActorUserId);
        builder.HasIndex(x => x.HospitalId);
        builder.HasIndex(x => x.Module);
        builder.HasIndex(x => x.Action);
        builder.HasIndex(x => x.Status);
    }
}
