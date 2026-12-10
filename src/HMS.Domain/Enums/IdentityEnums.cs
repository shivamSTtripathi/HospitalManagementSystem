namespace HMS.Domain.Enums;

/// <summary>
/// Categorizes system and custom roles by functional hospital domain.
/// </summary>
public enum RoleCategory
{
    PlatformAdministration = 1,
    HospitalOperations = 2,
    ClinicalStaff = 3,
    EmergencyAndInpatient = 4,
    Diagnostics = 5,
    Pharmacy = 6,
    Finance = 7,
    AdministrativeSupport = 8,
    ExternalAccess = 9
}

/// <summary>
/// Represents the dedicated login portal category for an HMS user account.
/// Access is always verified against actual database role assignments.
/// </summary>
public enum UserPortalType
{
    SuperAdmin = 1,
    HospitalAdmin = 2,
    Staff = 3,
    Patient = 4
}

/// <summary>
/// Outcome status of an audited action.
/// </summary>
public enum AuditActionStatus
{
    Success = 1,
    Failure = 2,
    Denied = 3
}

/// <summary>
/// Types of authentication and token lifecycle events recorded in AuthenticationLogs.
/// </summary>
public enum AuthEventType
{
    LoginSuccess = 1,
    LoginFailed = 2,
    AccountLocked = 3,
    Logout = 4,
    TokenRefreshed = 5,
    TokenRevoked = 6,
    TokenReuseDetected = 7,
    PasswordChanged = 8,
    PasswordResetRequested = 9,
    PasswordResetCompleted = 10,
    UnauthorizedPortalAttempt = 11
}
