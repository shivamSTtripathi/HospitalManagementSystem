using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Diagnostics;

/// <summary>
/// Hospital-configured radiology modality and imaging procedure definition.
/// </summary>
public sealed class RadiologyServiceMaster : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Modality { get; set; } = "X-Ray";
    public string? BodyPart { get; set; }
    public decimal Price { get; set; }
    public bool ContrastRequired { get; set; }
    public string? PreparationInstructions { get; set; }
    public int EstimatedMinutes { get; set; } = 30;
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
}

/// <summary>
/// Radiology diagnostic imaging order with accession tracking, modality scheduling, and PACS/DICOM references.
/// </summary>
public sealed class RadiologyOrder : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid RadiologyServiceMasterId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string AccessionNumber { get; set; } = string.Empty;
    public string Modality { get; set; } = string.Empty;
    public string ProcedureName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DiagnosticPriority Priority { get; set; } = DiagnosticPriority.Routine;
    public string? ClinicalIndication { get; set; }
    public RadiologyOrderStatus Status { get; set; } = RadiologyOrderStatus.Ordered;
    public DateTime OrderedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ScheduledAtUtc { get; set; }
    public string? ScheduledBy { get; set; }
    public Guid? PerformingTechnicianUserId { get; set; }
    public Guid? AssignedRadiologistUserId { get; set; }
    public string? StudyInstanceUid { get; set; }
    public string? PacsStudyUrl { get; set; }
    public DateTime? AcquiredAtUtc { get; set; }
    public string? AcquiredBy { get; set; }
    public string? CancellationReason { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public RadiologyServiceMaster RadiologyServiceMaster { get; set; } = null!;
    public RadiologyReport? Report { get; set; }
}

/// <summary>
/// Structured Radiology diagnostic report supporting Draft -> Verified -> Approved governance lock.
/// </summary>
public sealed class RadiologyReport : HospitalScopedEntity
{
    public Guid RadiologyOrderId { get; set; }
    public string ReportNumber { get; set; } = string.Empty;
    public string? Technique { get; set; }
    public string Findings { get; set; } = string.Empty;
    public string Impression { get; set; } = string.Empty;
    public string? Recommendations { get; set; }
    public bool CriticalFindingFlag { get; set; }
    public RadiologyReportStatus Status { get; set; } = RadiologyReportStatus.Draft;
    public int VersionNumber { get; set; } = 1;
    public DateTime? DraftedAtUtc { get; set; }
    public string? DraftedBy { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public string? VerifiedBy { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }

    public RadiologyOrder RadiologyOrder { get; set; } = null!;
}
