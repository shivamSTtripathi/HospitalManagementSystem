using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

// ==================== Laboratory (LIS) ====================

public sealed class LabTestMasterDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string SampleType { get; init; } = string.Empty;
    public string? ContainerType { get; init; }
    public string? Methodology { get; init; }
    public decimal Price { get; init; }
    public int TurnaroundHours { get; init; }
    public string? Unit { get; init; }
    public decimal? NormalRangeLow { get; init; }
    public decimal? NormalRangeHigh { get; init; }
    public decimal? CriticalLow { get; init; }
    public decimal? CriticalHigh { get; init; }
    public string? ReferenceRangeText { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateLabTestMasterRequest
{
    public Guid HospitalId { get; set; }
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
}

public sealed class LabTestProfileDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string ProfileCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; }
    public IReadOnlyList<LabTestMasterDto> Tests { get; init; } = [];
}

public sealed class CreateLabTestProfileRequest
{
    public Guid HospitalId { get; set; }
    public string ProfileCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Hematology";
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public List<Guid> LabTestMasterIds { get; set; } = [];
}

public sealed class LabOrderItemDto
{
    public Guid Id { get; init; }
    public Guid LabTestMasterId { get; init; }
    public string TestCode { get; init; } = string.Empty;
    public string TestName { get; init; } = string.Empty;
    public string SampleType { get; init; } = string.Empty;
    public string? Barcode { get; init; }
    public decimal UnitPrice { get; init; }
    public string? Unit { get; init; }
    public decimal? NormalRangeLow { get; init; }
    public decimal? NormalRangeHigh { get; init; }
    public decimal? CriticalLow { get; init; }
    public decimal? CriticalHigh { get; init; }
    public string? ReferenceRangeText { get; init; }
    public LabSampleStatus SampleStatus { get; init; }
    public DateTime? SampleCollectedAtUtc { get; init; }
    public string? SampleCollectedBy { get; init; }
    public string? RejectionReason { get; init; }
    public decimal? NumericResult { get; init; }
    public string? ResultValue { get; init; }
    public LabAbnormalFlag AbnormalFlag { get; init; }
    public string? Remarks { get; init; }
    public LabResultStatus ResultStatus { get; init; }
    public string? ProcessedBy { get; init; }
    public bool IsVerified { get; init; }
    public string? VerifiedBy { get; init; }
    public DateTime? VerifiedAtUtc { get; init; }
    public bool IsApproved { get; init; }
    public string? ApprovedBy { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
}

public sealed class LabCriticalAlertDto
{
    public Guid Id { get; init; }
    public Guid LabOrderId { get; init; }
    public Guid LabOrderItemId { get; init; }
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string OrderNumber { get; init; } = string.Empty;
    public string TestName { get; init; } = string.Empty;
    public string CriticalValue { get; init; } = string.Empty;
    public string? ReferenceSummary { get; init; }
    public LabAbnormalFlag Severity { get; init; }
    public DateTime TriggeredAtUtc { get; init; }
    public bool IsAcknowledged { get; init; }
    public DateTime? AcknowledgedAtUtc { get; init; }
    public string? AcknowledgedBy { get; init; }
    public string? AcknowledgmentNotes { get; init; }
}

public sealed class LabOrderDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public Guid? ConsultationId { get; init; }
    public Guid? AdmissionId { get; init; }
    public Guid? EmergencyCaseId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public DiagnosticPriority Priority { get; init; }
    public string? ClinicalNotes { get; init; }
    public LabOrderStatus Status { get; init; }
    public DateTime OrderedAtUtc { get; init; }
    public DateTime? CollectedAtUtc { get; init; }
    public DateTime? VerifiedAtUtc { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
    public string? ApprovedBy { get; init; }
    public IReadOnlyList<LabOrderItemDto> Items { get; init; } = [];
    public IReadOnlyList<LabCriticalAlertDto> CriticalAlerts { get; init; } = [];
}

public sealed class LabOrderListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? DoctorId { get; set; }
    public LabOrderStatus? Status { get; set; }
    public DiagnosticPriority? Priority { get; set; }
}

public sealed class CreateLabOrderRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public DiagnosticPriority Priority { get; set; } = DiagnosticPriority.Routine;
    public string? ClinicalNotes { get; set; }
    public List<Guid> LabTestMasterIds { get; set; } = [];
    public List<Guid> LabTestProfileIds { get; set; } = [];
}

public sealed class CollectLabSampleRequest
{
    public List<Guid>? OrderItemIds { get; set; }
}

public sealed class RejectLabSampleRequest
{
    public string RejectionReason { get; set; } = string.Empty;
}

public sealed class EnterLabResultRequest
{
    public decimal? NumericResult { get; set; }
    public string? ResultValue { get; set; }
    public string? Remarks { get; set; }
}

public sealed class AcknowledgeCriticalAlertRequest
{
    public string? Notes { get; set; }
}

public sealed class LabPatientHistoryPointDto
{
    public DateTime RecordedAtUtc { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string TestCode { get; init; } = string.Empty;
    public string TestName { get; init; } = string.Empty;
    public decimal? NumericResult { get; init; }
    public string? ResultValue { get; init; }
    public string? Unit { get; init; }
    public LabAbnormalFlag AbnormalFlag { get; init; }
}

public sealed class LabDashboardDto
{
    public int PendingCollectionCount { get; init; }
    public int InProcessingCount { get; init; }
    public int AwaitingVerificationCount { get; init; }
    public int ApprovedCount { get; init; }
    public int UnacknowledgedCriticalAlertsCount { get; init; }
}

// ==================== Radiology (RIS) & PACS ====================

public sealed class RadiologyServiceMasterDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Modality { get; init; } = string.Empty;
    public string? BodyPart { get; init; }
    public decimal Price { get; init; }
    public bool ContrastRequired { get; init; }
    public string? PreparationInstructions { get; init; }
    public int EstimatedMinutes { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateRadiologyServiceRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Modality { get; set; } = "X-Ray";
    public string? BodyPart { get; set; }
    public decimal Price { get; set; }
    public bool ContrastRequired { get; set; }
    public string? PreparationInstructions { get; set; }
    public int EstimatedMinutes { get; set; } = 30;
}

public sealed class RadiologyReportDto
{
    public Guid Id { get; init; }
    public Guid RadiologyOrderId { get; init; }
    public string ReportNumber { get; init; } = string.Empty;
    public string? Technique { get; init; }
    public string Findings { get; init; } = string.Empty;
    public string Impression { get; init; } = string.Empty;
    public string? Recommendations { get; init; }
    public bool CriticalFindingFlag { get; init; }
    public RadiologyReportStatus Status { get; init; }
    public int VersionNumber { get; init; }
    public DateTime? DraftedAtUtc { get; init; }
    public string? DraftedBy { get; init; }
    public DateTime? VerifiedAtUtc { get; init; }
    public string? VerifiedBy { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
    public string? ApprovedBy { get; init; }
}

public sealed class RadiologyOrderDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public Guid RadiologyServiceMasterId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string AccessionNumber { get; init; } = string.Empty;
    public string Modality { get; init; } = string.Empty;
    public string ProcedureName { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public DiagnosticPriority Priority { get; init; }
    public string? ClinicalIndication { get; init; }
    public RadiologyOrderStatus Status { get; init; }
    public DateTime OrderedAtUtc { get; init; }
    public DateTime? ScheduledAtUtc { get; init; }
    public string? StudyInstanceUid { get; init; }
    public string? PacsStudyUrl { get; init; }
    public DateTime? AcquiredAtUtc { get; init; }
    public RadiologyReportDto? Report { get; init; }
}

public sealed class RadiologyOrderListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? PatientId { get; set; }
    public string? Modality { get; set; }
    public RadiologyOrderStatus? Status { get; set; }
    public DiagnosticPriority? Priority { get; set; }
}

public sealed class CreateRadiologyOrderRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid RadiologyServiceMasterId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public DiagnosticPriority Priority { get; set; } = DiagnosticPriority.Routine;
    public string? ClinicalIndication { get; set; }
}

public sealed class ScheduleRadiologyOrderRequest
{
    public DateTime ScheduledAtUtc { get; set; }
    public Guid? PerformingTechnicianUserId { get; set; }
    public Guid? AssignedRadiologistUserId { get; set; }
}

public sealed class AcquireRadiologyStudyRequest
{
    public string? StudyInstanceUid { get; set; }
    public string? Notes { get; set; }
}

public sealed class UpsertRadiologyReportRequest
{
    public string? Technique { get; set; }
    public string Findings { get; set; } = string.Empty;
    public string Impression { get; set; } = string.Empty;
    public string? Recommendations { get; set; }
    public bool CriticalFindingFlag { get; set; }
}

public sealed class PacsStudyRegistrationResult
{
    public string StudyInstanceUid { get; init; } = string.Empty;
    public string PacsStudyUrl { get; init; } = string.Empty;
}
