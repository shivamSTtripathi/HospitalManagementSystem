using System.Linq.Expressions;
using HMS.Application.Interfaces;
using HMS.Domain.Common;
using HMS.Domain.Entities;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Entities.MasterData;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HMS.Infrastructure.Persistence;

/// <summary>
/// Primary Entity Framework Core database context for the Enterprise HMS Modular Monolith.
/// Preserves Phase 1 schema while integrating ASP.NET Core Identity and granular RBAC entities.
/// </summary>
public sealed class HmsDbContext
    : IdentityDbContext<
        AppUser,
        AppRole,
        Guid,
        IdentityUserClaim<Guid>,
        AppUserRole,
        IdentityUserLogin<Guid>,
        IdentityRoleClaim<Guid>,
        IdentityUserToken<Guid>>,
      IApplicationDbContext
{
    private readonly ICurrentUserService? _currentUserService;
    private readonly IDateTimeProvider? _dateTimeProvider;

    public HmsDbContext(DbContextOptions<HmsDbContext> options) : base(options)
    {
    }

    public HmsDbContext(
        DbContextOptions<HmsDbContext> options,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider) : base(options)
    {
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
    }

    // Phase 1 Foundation
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();

    // Phase 2 Identity & RBAC
    public DbSet<PermissionGroup> PermissionGroups => Set<PermissionGroup>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<UserHospitalAssignment> UserHospitalAssignments => Set<UserHospitalAssignment>();
    public DbSet<UserBranchAssignment> UserBranchAssignments => Set<UserBranchAssignment>();
    public DbSet<UserDepartmentAssignment> UserDepartmentAssignments => Set<UserDepartmentAssignment>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuthenticationLog> AuthenticationLogs => Set<AuthenticationLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Phase 3 Hospital Foundation
    public DbSet<MasterDataCategory> MasterDataCategories => Set<MasterDataCategory>();
    public DbSet<MasterDataValue> MasterDataValues => Set<MasterDataValue>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();
    public DbSet<Hospital> Hospitals => Set<Hospital>();
    public DbSet<HospitalBranch> HospitalBranches => Set<HospitalBranch>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorDepartment> DoctorDepartments => Set<DoctorDepartment>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<PatientAddress> PatientAddresses => Set<PatientAddress>();
    public DbSet<PatientContact> PatientContacts => Set<PatientContact>();
    public DbSet<PatientDuplicateReview> PatientDuplicateReviews => Set<PatientDuplicateReview>();

    // Phase 4 OPD & Appointments
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<DoctorUnavailablePeriod> DoctorUnavailablePeriods => Set<DoctorUnavailablePeriod>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistories => Set<AppointmentStatusHistory>();
    public DbSet<OpdRegistration> OpdRegistrations => Set<OpdRegistration>();
    public DbSet<OpdQueue> OpdQueues => Set<OpdQueue>();
    public DbSet<OpdQueueHistory> OpdQueueHistories => Set<OpdQueueHistory>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<ConsultationVitals> ConsultationVitals => Set<ConsultationVitals>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<decimal>()
            .HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Normalize ASP.NET Core Identity table names cleanly
        modelBuilder.Entity<AppUser>().ToTable("Users");
        modelBuilder.Entity<AppRole>().ToTable("Roles");
        modelBuilder.Entity<AppUserRole>().ToTable("UserRoles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HmsDbContext).Assembly);
        ApplySoftDeleteQueryFilters(modelBuilder);

        // Matching query filters on join/dependent entities referencing soft-deletable principals
        modelBuilder.Entity<AppUserRole>().HasQueryFilter(ur => !ur.User.IsDeleted && !ur.Role.IsDeleted);
        modelBuilder.Entity<RolePermission>().HasQueryFilter(rp => !rp.Role.IsDeleted && !rp.Permission.IsDeleted);
        modelBuilder.Entity<UserPermission>().HasQueryFilter(up => !up.User.IsDeleted && !up.Permission.IsDeleted);
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(rt => !rt.User.IsDeleted);
        modelBuilder.Entity<DoctorDepartment>().HasQueryFilter(dd => !dd.Doctor.IsDeleted && !dd.Department.IsDeleted);
        modelBuilder.Entity<AppointmentStatusHistory>().HasQueryFilter(h => !h.Appointment.IsDeleted);
        modelBuilder.Entity<OpdQueueHistory>().HasQueryFilter(h => !h.OpdQueue.IsDeleted);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditMetadata();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditMetadata()
    {
        var utcNow = _dateTimeProvider?.UtcNow ?? DateTime.UtcNow;
        var actor = _currentUserService?.UserId ?? _currentUserService?.UserName ?? "system";

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAtUtc = utcNow;
                    entry.Entity.CreatedBy ??= actor;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAtUtc = utcNow;
                    entry.Entity.UpdatedBy = actor;
                    break;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.DeletedAtUtc = utcNow;
                entry.Entity.DeletedBy = actor;
            }
        }
    }

    private static void ApplySoftDeleteQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var isDeletedProp = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
            var filter = Expression.Lambda(Expression.Equal(isDeletedProp, Expression.Constant(false)), parameter);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }
    }
}
