using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Opd;

/// <summary>
/// Recurring weekly consultation availability window for a doctor at a specific hospital branch.
/// StartTime, EndTime, and optional Break times are stored in the hospital's configured timezone.
/// </summary>
public sealed class DoctorAvailability : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DoctorId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public TimeOnly? BreakStartTime { get; set; }
    public TimeOnly? BreakEndTime { get; set; }
    public int SlotDurationMinutes { get; set; } = 15;
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
}

/// <summary>
/// Specific leave, holiday, or unavailable date-time period stored in UTC during which bookings are rejected.
/// </summary>
public sealed class DoctorUnavailablePeriod : HospitalScopedEntity
{
    public Guid? BranchId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime StartDateTimeUtc { get; set; }
    public DateTime EndDateTimeUtc { get; set; }
    public DoctorUnavailablePeriodType PeriodType { get; set; } = DoctorUnavailablePeriodType.Leave;
    public string Reason { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch? Branch { get; set; }
    public Doctor Doctor { get; set; } = null!;
}

/// <summary>
/// Scheduled outpatient appointment with local schedule fields, UTC timestamps, and controlled status history.
/// </summary>
public sealed class Appointment : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public string AppointmentNumber { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public DateTime StartDateTimeUtc { get; set; }
    public DateTime EndDateTimeUtc { get; set; }
    public string AppointmentType { get; set; } = "New Consultation";
    public string ConsultationType { get; set; } = "In-Person";
    public string BookingSource { get; set; } = "Staff";
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public string? ReasonForVisit { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    public Guid? RescheduledFromAppointmentId { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Appointment? RescheduledFromAppointment { get; set; }
    public ICollection<AppointmentStatusHistory> StatusHistories { get; set; } = [];
}

/// <summary>
/// Immutable transition log for every appointment status change, cancellation, or reschedule.
/// </summary>
public sealed class AppointmentStatusHistory : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public AppointmentStatus? FromStatus { get; set; }
    public AppointmentStatus ToStatus { get; set; }
    public string? ChangedBy { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public string? Remarks { get; set; }

    public Appointment Appointment { get; set; } = null!;
}

/// <summary>
/// Outpatient visit registration created either from an existing appointment or as a walk-in registration.
/// </summary>
public sealed class OpdRegistration : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public string OpdNumber { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }
    public DateTime RegistrationDateTimeUtc { get; set; } = DateTime.UtcNow;
    public bool IsWalkIn { get; set; }
    public OpdRegistrationStatus Status { get; set; } = OpdRegistrationStatus.InQueue;
    public string? ChiefComplaint { get; set; }
    public decimal ConsultationFee { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Appointment? Appointment { get; set; }
    public OpdQueue? QueueEntry { get; set; }
    public Consultation? Consultation { get; set; }
}

/// <summary>
/// Queue token entry scoped to hospital, branch, doctor, and visit date with atomic token generation.
/// </summary>
public sealed class OpdQueue : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public Guid OpdRegistrationId { get; set; }
    public DateOnly QueueDate { get; set; }
    public int TokenNumber { get; set; }
    public QueueStatus Status { get; set; } = QueueStatus.Waiting;
    public int PriorityOrder { get; set; }
    public DateTime QueuedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CalledAtUtc { get; set; }
    public DateTime? ConsultationStartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? CurrentRemarks { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public OpdRegistration OpdRegistration { get; set; } = null!;
    public ICollection<OpdQueueHistory> Histories { get; set; } = [];
}

/// <summary>
/// Immutable transition log for OPD queue status progression (Waiting, Called, Skipped, Requeued, etc.).
/// </summary>
public sealed class OpdQueueHistory : BaseEntity
{
    public Guid OpdQueueId { get; set; }
    public QueueStatus? FromStatus { get; set; }
    public QueueStatus ToStatus { get; set; }
    public string? ChangedBy { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public string? Remarks { get; set; }

    public OpdQueue OpdQueue { get; set; } = null!;
}

/// <summary>
/// Foundational OPD consultation workspace record linked to an OPD registration and optional queue/appointment.
/// Strictly restricted to authorized clinical personnel.
/// </summary>
public sealed class Consultation : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public Guid OpdRegistrationId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? OpdQueueId { get; set; }
    public string ConsultationNumber { get; set; } = string.Empty;
    public DateTime ConsultationDateUtc { get; set; } = DateTime.UtcNow;
    public string ChiefComplaint { get; set; } = string.Empty;
    public string? Symptoms { get; set; }
    public string? ClinicalObservations { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? PreliminaryDiagnosis { get; set; }
    public string? DoctorNotes { get; set; }
    public ConsultationStatus Status { get; set; } = ConsultationStatus.Draft;
    public DateTime? CompletedAtUtc { get; set; }
    public string? CompletedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public OpdRegistration OpdRegistration { get; set; } = null!;
    public Appointment? Appointment { get; set; }
    public OpdQueue? OpdQueue { get; set; }
    public ConsultationVitals? Vitals { get; set; }
}

/// <summary>
/// Vital signs captured during an OPD consultation.
/// </summary>
public sealed class ConsultationVitals : AuditableEntity
{
    public Guid ConsultationId { get; set; }
    public decimal? TemperatureCelsius { get; set; }
    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public int? PulseRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? SpO2Percent { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? HeightCm { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public string? RecordedBy { get; set; }

    public Consultation Consultation { get; set; } = null!;
}
