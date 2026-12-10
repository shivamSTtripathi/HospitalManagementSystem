namespace HMS.Domain.Enums;

/// <summary>
/// Categories for doctor leave, holiday, or blocked unavailability periods.
/// </summary>
public enum DoctorUnavailablePeriodType
{
    Leave = 1,
    Unavailable = 2,
    Holiday = 3,
    EmergencyBlock = 4
}

/// <summary>
/// Lifecycle status for an outpatient appointment with controlled transitions.
/// </summary>
public enum AppointmentStatus
{
    Scheduled = 1,
    Confirmed = 2,
    Arrived = 3,
    InProgress = 4,
    Completed = 5,
    Cancelled = 6,
    NoShow = 7
}

/// <summary>
/// Lifecycle status for an OPD visit registration.
/// </summary>
public enum OpdRegistrationStatus
{
    Registered = 1,
    InQueue = 2,
    InConsultation = 3,
    Completed = 4,
    Cancelled = 5
}

/// <summary>
/// Queue token state transitions for a patient waiting for OPD consultation.
/// </summary>
public enum QueueStatus
{
    Waiting = 1,
    Called = 2,
    InConsultation = 3,
    Completed = 4,
    Skipped = 5,
    Cancelled = 6
}

/// <summary>
/// Clinical consultation state. Completed consultations cannot be edited casually.
/// </summary>
public enum ConsultationStatus
{
    Draft = 1,
    Completed = 2
}
