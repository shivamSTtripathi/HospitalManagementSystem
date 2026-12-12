using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Inpatient;

/// <summary>
/// Hospital ward container scoped to hospital, branch, and optional department.
/// </summary>
public sealed class Ward : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string WardCategory { get; set; } = "General";
    public string? Floor { get; set; }
    public int TotalCapacity { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department? Department { get; set; }
    public ICollection<Room> Rooms { get; set; } = [];
    public ICollection<Bed> Beds { get; set; } = [];
}

/// <summary>
/// Physical room inside a ward (Private, Semi-Private, ICU Bay, General Hall, Isolation).
/// </summary>
public sealed class Room : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid WardId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = "General";
    public decimal DailyCharge { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Ward Ward { get; set; } = null!;
    public ICollection<Bed> Beds { get; set; } = [];
}

/// <summary>
/// Individual bed protected by RowVersion and BedAssignments filtered unique constraint against double allocation.
/// </summary>
public sealed class Bed : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid WardId { get; set; }
    public Guid? RoomId { get; set; }
    public string BedNumber { get; set; } = string.Empty;
    public string BedCategory { get; set; } = "General";
    public decimal DailyRate { get; set; }
    public BedStatus Status { get; set; } = BedStatus.Available;
    public Guid? CurrentAdmissionId { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Ward Ward { get; set; } = null!;
    public Room? Room { get; set; }
}

/// <summary>
/// Inpatient (IPD) admission lifecycle record tracking approvals, bed assignments, progress notes, and discharge.
/// </summary>
public sealed class Admission : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public string AdmissionNumber { get; set; } = string.Empty;
    public DateTime AdmissionDateUtc { get; set; } = DateTime.UtcNow;
    public DateOnly? ExpectedDischargeDate { get; set; }
    public AdmissionType AdmissionType { get; set; } = AdmissionType.Planned;
    public AdmissionStatus Status { get; set; } = AdmissionStatus.Requested;
    public Guid? CurrentWardId { get; set; }
    public Guid? CurrentBedId { get; set; }
    public string AdmittingDiagnosis { get; set; } = string.Empty;
    public string? AdmissionNotes { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? ActualDischargeDateUtc { get; set; }
    public string? DischargedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Ward? CurrentWard { get; set; }
    public Bed? CurrentBed { get; set; }
    public ICollection<BedAssignment> BedAssignments { get; set; } = [];
    public ICollection<IpdProgressNote> ProgressNotes { get; set; } = [];
    public DischargeSummary? DischargeSummary { get; set; }
}

/// <summary>
/// Immutable bed allocation and transfer history per admission. Filtered unique index enforces at most one IsCurrent=1 per Bed.
/// </summary>
public sealed class BedAssignment : HospitalScopedEntity
{
    public Guid AdmissionId { get; set; }
    public Guid WardId { get; set; }
    public Guid BedId { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReleasedAtUtc { get; set; }
    public string? TransferReason { get; set; }
    public string? AssignedBy { get; set; }
    public bool IsCurrent { get; set; } = true;

    public Admission Admission { get; set; } = null!;
    public Ward Ward { get; set; } = null!;
    public Bed Bed { get; set; } = null!;
}

/// <summary>
/// Daily inpatient physician progress/round notes.
/// </summary>
public sealed class IpdProgressNote : HospitalScopedEntity
{
    public Guid AdmissionId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public DateTime NoteDateUtc { get; set; } = DateTime.UtcNow;
    public string NoteType { get; set; } = "DailyProgress";
    public string ClinicalSummary { get; set; } = string.Empty;
    public string? Assessment { get; set; }
    public string? Plan { get; set; }
    public string? RecordedBy { get; set; }

    public Admission Admission { get; set; } = null!;
    public Doctor? Doctor { get; set; }
    public Patient Patient { get; set; } = null!;
}

/// <summary>
/// Multi-clearance inpatient discharge record (Doctor, Nursing, Pharmacy, Billing clearances) and clinical discharge summary.
/// </summary>
public sealed class DischargeSummary : HospitalScopedEntity
{
    public Guid AdmissionId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public string SummaryNumber { get; set; } = string.Empty;

    public bool DoctorCleared { get; set; }
    public string? DoctorClearedBy { get; set; }
    public DateTime? DoctorClearedAtUtc { get; set; }

    public bool NursingCleared { get; set; }
    public string? NursingClearedBy { get; set; }
    public DateTime? NursingClearedAtUtc { get; set; }

    public bool PharmacyCleared { get; set; }
    public string? PharmacyClearedBy { get; set; }
    public DateTime? PharmacyClearedAtUtc { get; set; }

    public bool BillingCleared { get; set; }
    public string? BillingClearedBy { get; set; }
    public DateTime? BillingClearedAtUtc { get; set; }

    public string FinalDiagnosis { get; set; } = string.Empty;
    public string? TreatmentGiven { get; set; }
    public string? ConditionAtDischarge { get; set; }
    public string? DischargeMedicationsSummary { get; set; }
    public string? FollowUpInstructions { get; set; }

    public bool IsFinalized { get; set; }
    public DateTime? FinalizedAtUtc { get; set; }
    public string? FinalizedBy { get; set; }

    public Admission Admission { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
}

/// <summary>
/// Shift nursing assignment linking a nurse user to an inpatient admission.
/// </summary>
public sealed class NursingAssignment : HospitalScopedEntity
{
    public Guid AdmissionId { get; set; }
    public Guid NurseUserId { get; set; }
    public string NurseName { get; set; } = string.Empty;
    public string ShiftName { get; set; } = "Day";
    public DateTime AssignedFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AssignedToUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public string? HandoverNotes { get; set; }

    public Admission Admission { get; set; } = null!;
}

/// <summary>
/// Inpatient nursing vital signs, intake/output chart, pain score, and fall-risk observation.
/// </summary>
public sealed class NursingVitalRecord : HospitalScopedEntity
{
    public Guid AdmissionId { get; set; }
    public Guid PatientId { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public decimal? TemperatureCelsius { get; set; }
    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public int? PulseRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? SpO2Percent { get; set; }
    public int? IntakeMl { get; set; }
    public int? OutputMl { get; set; }
    public int? PainScore { get; set; }
    public string? FallRiskLevel { get; set; }
    public string? RecordedBy { get; set; }

    public Admission Admission { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
}

/// <summary>
/// Inpatient nursing care, observation, wound care, and shift handover notes.
/// </summary>
public sealed class NursingNote : HospitalScopedEntity
{
    public Guid AdmissionId { get; set; }
    public Guid PatientId { get; set; }
    public string NoteCategory { get; set; } = "Observation";
    public string Notes { get; set; } = string.Empty;
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public string? RecordedBy { get; set; }

    public Admission Admission { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
}

/// <summary>
/// Inpatient Medication Administration Record (MAR) tracking scheduled and executed doses.
/// </summary>
public sealed class MedicationAdministrationRecord : HospitalScopedEntity
{
    public Guid AdmissionId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? PrescriptionItemId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Route { get; set; } = "Oral";
    public DateTime ScheduledTimeUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AdministeredAtUtc { get; set; }
    public MarStatus Status { get; set; } = MarStatus.Scheduled;
    public string? AdministeredBy { get; set; }
    public string? Notes { get; set; }

    public Admission Admission { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
}

/// <summary>
/// Emergency department case tracking triage, doctor/nurse assignment, treatment, and admission/discharge disposition.
/// </summary>
public sealed class EmergencyCase : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public string EmergencyNumber { get; set; } = string.Empty;
    public DateTime ArrivalDateTimeUtc { get; set; } = DateTime.UtcNow;
    public string ArrivalMode { get; set; } = "Walk-In";
    public TriageLevel TriageCategory { get; set; } = TriageLevel.UrgentYellow;
    public string ChiefComplaint { get; set; } = string.Empty;
    public Guid? AssignedDoctorId { get; set; }
    public Guid? AssignedNurseUserId { get; set; }
    public string? InitialAssessmentNotes { get; set; }
    public string? TreatmentNotes { get; set; }
    public EmergencyStatus Status { get; set; } = EmergencyStatus.Registered;
    public Guid? LinkedAdmissionId { get; set; }
    public string? OutcomeNotes { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department? Department { get; set; }
    public Patient? Patient { get; set; }
    public Doctor? AssignedDoctor { get; set; }
    public ICollection<TriageAssessment> TriageAssessments { get; set; } = [];
}

/// <summary>
/// Initial or repeat triage vitals and acuity assessment for an EmergencyCase.
/// </summary>
public sealed class TriageAssessment : AuditableEntity
{
    public Guid EmergencyCaseId { get; set; }
    public TriageLevel TriageLevel { get; set; }
    public decimal? TemperatureCelsius { get; set; }
    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public int? PulseRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? SpO2Percent { get; set; }
    public string ConsciousnessLevel { get; set; } = "Alert";
    public string? AllergiesFlagged { get; set; }
    public string? AssessmentNotes { get; set; }
    public DateTime AssessedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssessedBy { get; set; }

    public EmergencyCase EmergencyCase { get; set; } = null!;
}
