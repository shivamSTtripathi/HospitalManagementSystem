using HMS.Domain.Common;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Clinical;

/// <summary>
/// Documented patient allergy evaluated automatically during electronic prescribing.
/// </summary>
public sealed class PatientAllergy : HospitalScopedEntity
{
    public Guid PatientId { get; set; }
    public string Allergen { get; set; } = string.Empty;
    public string AllergyType { get; set; } = "Drug";
    public AllergySeverity Severity { get; set; } = AllergySeverity.Moderate;
    public string? Reaction { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public string? RecordedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
}

/// <summary>
/// Versioned clinical EMR/EHR document supporting Draft, Signed, Locked, and Amended states.
/// Signed records cannot be overwritten silently; modifications create audited amendments.
/// </summary>
public sealed class ClinicalRecord : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public string RecordNumber { get; set; } = string.Empty;
    public string RecordType { get; set; } = "ClinicalNote";
    public string Title { get; set; } = string.Empty;
    public string? PresentComplaints { get; set; }
    public string? MedicalHistory { get; set; }
    public string? SurgicalHistory { get; set; }
    public string? FamilyHistory { get; set; }
    public string? ExaminationFindings { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
    public int CurrentVersionNumber { get; set; } = 1;
    public ClinicalRecordStatus Status { get; set; } = ClinicalRecordStatus.Draft;
    public DateTime? SignedAtUtc { get; set; }
    public string? SignedBy { get; set; }
    public DateTime? LockedAtUtc { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Consultation? Consultation { get; set; }
    public ICollection<ClinicalRecordVersion> Versions { get; set; } = [];
}

/// <summary>
/// Immutable historical snapshot preserving every signed or amended state of a ClinicalRecord.
/// </summary>
public sealed class ClinicalRecordVersion : BaseEntity
{
    public Guid ClinicalRecordId { get; set; }
    public int VersionNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? PresentComplaints { get; set; }
    public string? MedicalHistory { get; set; }
    public string? SurgicalHistory { get; set; }
    public string? FamilyHistory { get; set; }
    public string? ExaminationFindings { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
    public ClinicalRecordStatus StatusAtVersion { get; set; }
    public string ChangeType { get; set; } = "InitialDraft";
    public string? AmendmentReason { get; set; }
    public string AuthoredBy { get; set; } = string.Empty;
    public DateTime AuthoredAtUtc { get; set; } = DateTime.UtcNow;

    public ClinicalRecord ClinicalRecord { get; set; } = null!;
}

/// <summary>
/// Electronic prescription linked to OPD consultation, inpatient admission, or emergency encounter.
/// </summary>
public sealed class Prescription : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public string PrescriptionNumber { get; set; } = string.Empty;
    public DateTime PrescribedAtUtc { get; set; } = DateTime.UtcNow;
    public PrescriptionStatus Status { get; set; } = PrescriptionStatus.Draft;
    public bool AllergyWarningAcknowledged { get; set; }
    public string? WarningSummary { get; set; }
    public string? Notes { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Consultation? Consultation { get; set; }
    public ICollection<PrescriptionItem> Items { get; set; } = [];
}

/// <summary>
/// Individual medication line item on an electronic prescription.
/// </summary>
public sealed class PrescriptionItem : BaseEntity
{
    public Guid PrescriptionId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? GenericName { get; set; }
    public string? Strength { get; set; }
    public string DosageForm { get; set; } = "Tablet";
    public string Dosage { get; set; } = string.Empty;
    public string Route { get; set; } = "Oral";
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; } = 5;
    public int Quantity { get; set; } = 1;
    public string? Instructions { get; set; }
    public int DispensedQuantity { get; set; }

    public Prescription Prescription { get; set; } = null!;
}
