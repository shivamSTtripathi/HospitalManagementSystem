using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Diagnostics;

/// <summary>
/// Hospital-configured laboratory test definition with sample requirements, pricing, and critical/reference bounds.
/// </summary>
public sealed class LabTestMaster : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Hematology";
    public string SampleType { get; set; } = "Blood";
    public string? ContainerType { get; set; }
    public string? Methodology { get; set; }
    public decimal Price { get; set; }
    public int TurnaroundHours { get; set; } = 4;
    public string? Unit { get; set; }
    public decimal? NormalRangeLow { get; set; }
    public decimal? NormalRangeHigh { get; set; }
    public decimal? CriticalLow { get; set; }
    public decimal? CriticalHigh { get; set; }
    public string? ReferenceRangeText { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
}

/// <summary>
/// Reusable multi-test diagnostic panel/profile (e.g., Complete Blood Count, Renal Function Panel).
/// </summary>
public sealed class LabTestProfile : HospitalScopedEntity
{
    public string ProfileCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Hematology";
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public ICollection<LabTestProfileItem> Items { get; set; } = [];
}

/// <summary>
/// Join item mapping a LabTestProfile to individual LabTestMaster entries.
/// </summary>
public sealed class LabTestProfileItem : BaseEntity
{
    public Guid LabTestProfileId { get; set; }
    public Guid LabTestMasterId { get; set; }
    public int DisplayOrder { get; set; }

    public LabTestProfile LabTestProfile { get; set; } = null!;
    public LabTestMaster LabTestMaster { get; set; } = null!;
}

/// <summary>
/// Clinical laboratory order linking OPD/IPD/Emergency encounters with specimen collection and multi-stage result verification.
/// </summary>
public sealed class LabOrder : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DiagnosticPriority Priority { get; set; } = DiagnosticPriority.Routine;
    public string? ClinicalNotes { get; set; }
    public LabOrderStatus Status { get; set; } = LabOrderStatus.Ordered;
    public DateTime OrderedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CollectedAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }
    public string? CancellationReason { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public ICollection<LabOrderItem> Items { get; set; } = [];
    public ICollection<LabCriticalAlert> CriticalAlerts { get; set; } = [];
}

/// <summary>
/// Individual ordered lab test, specimen barcode lifecycle, numeric/text result, and verification/approval metadata.
/// </summary>
public sealed class LabOrderItem : HospitalScopedEntity
{
    public Guid LabOrderId { get; set; }
    public Guid LabTestMasterId { get; set; }
    public string TestCode { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public string SampleType { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Unit { get; set; }
    public decimal? NormalRangeLow { get; set; }
    public decimal? NormalRangeHigh { get; set; }
    public decimal? CriticalLow { get; set; }
    public decimal? CriticalHigh { get; set; }
    public string? ReferenceRangeText { get; set; }

    public LabSampleStatus SampleStatus { get; set; } = LabSampleStatus.Pending;
    public DateTime? SampleCollectedAtUtc { get; set; }
    public string? SampleCollectedBy { get; set; }
    public string? RejectionReason { get; set; }

    public decimal? NumericResult { get; set; }
    public string? ResultValue { get; set; }
    public LabAbnormalFlag AbnormalFlag { get; set; } = LabAbnormalFlag.Normal;
    public string? Remarks { get; set; }

    public LabResultStatus ResultStatus { get; set; } = LabResultStatus.Pending;
    public DateTime? ProcessedAtUtc { get; set; }
    public string? ProcessedBy { get; set; }
    public bool IsVerified { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public string? VerifiedBy { get; set; }
    public bool IsApproved { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }

    public LabOrder LabOrder { get; set; } = null!;
    public LabTestMaster LabTestMaster { get; set; } = null!;
}

/// <summary>
/// Automatically raised critical value clinical alert requiring physician/lab acknowledgment.
/// </summary>
public sealed class LabCriticalAlert : HospitalScopedEntity
{
    public Guid LabOrderId { get; set; }
    public Guid LabOrderItemId { get; set; }
    public Guid PatientId { get; set; }
    public string TestName { get; set; } = string.Empty;
    public string CriticalValue { get; set; } = string.Empty;
    public string? ReferenceSummary { get; set; }
    public LabAbnormalFlag Severity { get; set; } = LabAbnormalFlag.CriticalHigh;
    public DateTime TriggeredAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsAcknowledged { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
    public string? AcknowledgedBy { get; set; }
    public string? AcknowledgmentNotes { get; set; }

    public LabOrder LabOrder { get; set; } = null!;
    public LabOrderItem LabOrderItem { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
}
