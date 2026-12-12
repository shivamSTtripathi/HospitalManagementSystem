namespace HMS.Domain.Enums;

/// <summary>
/// Real-time occupancy and operational status of a hospital bed.
/// </summary>
public enum BedStatus
{
    Available = 1,
    Reserved = 2,
    Occupied = 3,
    Cleaning = 4,
    Maintenance = 5,
    Blocked = 6
}

/// <summary>
/// Controlled lifecycle states for an inpatient hospital admission.
/// </summary>
public enum AdmissionStatus
{
    Requested = 1,
    Approved = 2,
    Admitted = 3,
    Active = 4,
    Transferred = 5,
    DischargePlanned = 6,
    Discharged = 7,
    Cancelled = 8
}

/// <summary>
/// Mode of inpatient admission.
/// </summary>
public enum AdmissionType
{
    Planned = 1,
    Emergency = 2,
    Transfer = 3,
    Direct = 4
}

/// <summary>
/// Five-tier emergency triage acuity scale.
/// </summary>
public enum TriageLevel
{
    ResuscitationRed = 1,
    EmergentOrange = 2,
    UrgentYellow = 3,
    LessUrgentGreen = 4,
    NonUrgentBlue = 5
}

/// <summary>
/// Emergency department case progression states.
/// </summary>
public enum EmergencyStatus
{
    Registered = 1,
    Triaged = 2,
    UnderTreatment = 3,
    Observation = 4,
    AdmittedToIpd = 5,
    Discharged = 6,
    ReferredOut = 7
}

/// <summary>
/// Clinical EMR governance state; Signed and Locked records cannot be overwritten directly.
/// </summary>
public enum ClinicalRecordStatus
{
    Draft = 1,
    Signed = 2,
    Locked = 3,
    Amended = 4
}

/// <summary>
/// Electronic prescription approval and dispensing state.
/// </summary>
public enum PrescriptionStatus
{
    Draft = 1,
    Approved = 2,
    PartiallyDispensed = 3,
    Dispensed = 4,
    Cancelled = 5
}

/// <summary>
/// Medication Administration Record (MAR) execution status.
/// </summary>
public enum MarStatus
{
    Scheduled = 1,
    Administered = 2,
    Held = 3,
    Refused = 4,
    Missed = 5
}

/// <summary>
/// Severity classification for recorded patient allergies.
/// </summary>
public enum AllergySeverity
{
    Mild = 1,
    Moderate = 2,
    Severe = 3,
    LifeThreatening = 4
}
