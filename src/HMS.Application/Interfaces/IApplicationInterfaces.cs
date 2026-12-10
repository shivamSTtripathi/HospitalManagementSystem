using HMS.Domain.Entities;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Entities.MasterData;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Interfaces;

/// <summary>
/// Abstraction over the HMS relational database context for Application use cases.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<SystemSetting> SystemSettings { get; }
    DbSet<FeatureFlag> FeatureFlags { get; }
    DbSet<ErrorLog> ErrorLogs { get; }

    DbSet<AppUser> Users { get; }
    DbSet<AppRole> Roles { get; }
    DbSet<AppUserRole> UserRoles { get; }
    DbSet<PermissionGroup> PermissionGroups { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserPermission> UserPermissions { get; }
    DbSet<UserHospitalAssignment> UserHospitalAssignments { get; }
    DbSet<UserBranchAssignment> UserBranchAssignments { get; }
    DbSet<UserDepartmentAssignment> UserDepartmentAssignments { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuthenticationLog> AuthenticationLogs { get; }
    DbSet<AuditLog> AuditLogs { get; }

    // Phase 3 Hospital Foundation
    DbSet<MasterDataCategory> MasterDataCategories { get; }
    DbSet<MasterDataValue> MasterDataValues { get; }
    DbSet<NumberSequence> NumberSequences { get; }
    DbSet<Hospital> Hospitals { get; }
    DbSet<HospitalBranch> HospitalBranches { get; }
    DbSet<Department> Departments { get; }
    DbSet<Doctor> Doctors { get; }
    DbSet<DoctorDepartment> DoctorDepartments { get; }
    DbSet<StaffMember> StaffMembers { get; }
    DbSet<Patient> Patients { get; }
    DbSet<PatientAddress> PatientAddresses { get; }
    DbSet<PatientContact> PatientContacts { get; }
    DbSet<PatientDuplicateReview> PatientDuplicateReviews { get; }

    // Phase 4 OPD & Appointments
    DbSet<DoctorAvailability> DoctorAvailabilities { get; }
    DbSet<DoctorUnavailablePeriod> DoctorUnavailablePeriods { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<AppointmentStatusHistory> AppointmentStatusHistories { get; }
    DbSet<OpdRegistration> OpdRegistrations { get; }
    DbSet<OpdQueue> OpdQueues { get; }
    DbSet<OpdQueueHistory> OpdQueueHistories { get; }
    DbSet<Consultation> Consultations { get; }
    DbSet<ConsultationVitals> ConsultationVitals { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Executes atomic multi-table operations inside a serializable database transaction with execution strategy retry.
/// </summary>
public interface ITransactionExecutor
{
    Task<T> ExecuteSerializableAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default);
    Task ExecuteSerializableAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}

/// <summary>
/// Provides the authenticated caller identity, roles, and hospital/branch/department scopes.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    Guid? UserGuidId { get; }
    string? UserName { get; }
    Guid? HospitalId { get; }
    Guid? BranchId { get; }
    Guid? DepartmentId { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlyCollection<Guid> AssignedHospitalIds { get; }
    IReadOnlyCollection<Guid> AssignedBranchIds { get; }
    IReadOnlyCollection<Guid> AssignedDepartmentIds { get; }
    bool IsSuperAdmin { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
    string? TraceId { get; }
    bool IsAuthenticated { get; }
}

/// <summary>
/// Abstraction over system clock to enforce UTC timestamps and deterministic testing.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

/// <summary>
/// Persists unhandled or critical diagnostic exceptions safely without leaking secrets.
/// </summary>
public interface IErrorLogService
{
    Task LogAsync(
        string traceId,
        string? requestPath,
        string? httpMethod,
        int statusCode,
        Exception exception,
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Queries live database connectivity and metadata for health diagnostics.
/// </summary>
public interface IDatabaseHealthService
{
    Task<DTOs.DatabaseHealthDto> CheckAsync(CancellationToken cancellationToken = default);
}
