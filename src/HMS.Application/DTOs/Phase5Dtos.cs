using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

// ==================== Clinical EMR & Allergies ====================

public sealed class PatientAllergyDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string Allergen { get; init; } = string.Empty;
    public string AllergyType { get; init; } = string.Empty;
    public AllergySeverity Severity { get; init; }
    public string? Reaction { get; init; }
    public bool IsActive { get; init; }
    public DateTime RecordedAtUtc { get; init; }
    public string? RecordedBy { get; init; }
}

public sealed class CreatePatientAllergyRequest
{
    public Guid HospitalId { get; set; }
    public Guid PatientId { get; set; }
    public string Allergen { get; set; } = string.Empty;
    public string AllergyType { get; set; } = "Drug";
    public AllergySeverity Severity { get; set; } = AllergySeverity.Moderate;
    public string? Reaction { get; set; }
}

public sealed class ClinicalRecordVersionDto
{
    public Guid Id { get; init; }
    public int VersionNumber { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? PresentComplaints { get; init; }
    public string? MedicalHistory { get; init; }
    public string? SurgicalHistory { get; init; }
    public string? FamilyHistory { get; init; }
    public string? ExaminationFindings { get; init; }
    public string? Diagnosis { get; init; }
    public string? TreatmentPlan { get; init; }
    public ClinicalRecordStatus StatusAtVersion { get; init; }
    public string ChangeType { get; init; } = string.Empty;
    public string? AmendmentReason { get; init; }
    public string AuthoredBy { get; init; } = string.Empty;
    public DateTime AuthoredAtUtc { get; init; }
}

public sealed class ClinicalRecordDto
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
    public string RecordNumber { get; init; } = string.Empty;
    public string RecordType { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? PresentComplaints { get; init; }
    public string? MedicalHistory { get; init; }
    public string? SurgicalHistory { get; init; }
    public string? FamilyHistory { get; init; }
    public string? ExaminationFindings { get; init; }
    public string? Diagnosis { get; init; }
    public string? TreatmentPlan { get; init; }
    public int CurrentVersionNumber { get; init; }
    public ClinicalRecordStatus Status { get; init; }
    public DateTime? SignedAtUtc { get; init; }
    public string? SignedBy { get; init; }
    public DateTime? LockedAtUtc { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public IReadOnlyList<ClinicalRecordVersionDto> Versions { get; init; } = [];
}

public sealed class ClinicalRecordListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? AdmissionId { get; set; }
    public ClinicalRecordStatus? Status { get; set; }
}

public sealed class CreateClinicalRecordRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public string RecordType { get; set; } = "ClinicalNote";
    public string Title { get; set; } = string.Empty;
    public string? PresentComplaints { get; set; }
    public string? MedicalHistory { get; set; }
    public string? SurgicalHistory { get; set; }
    public string? FamilyHistory { get; set; }
    public string? ExaminationFindings { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
}

public sealed class UpdateClinicalRecordRequest
{
    public string Title { get; set; } = string.Empty;
    public string? PresentComplaints { get; set; }
    public string? MedicalHistory { get; set; }
    public string? SurgicalHistory { get; set; }
    public string? FamilyHistory { get; set; }
    public string? ExaminationFindings { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
}

public sealed class AmendClinicalRecordRequest
{
    public string AmendmentReason { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? PresentComplaints { get; set; }
    public string? MedicalHistory { get; set; }
    public string? SurgicalHistory { get; set; }
    public string? FamilyHistory { get; set; }
    public string? ExaminationFindings { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
}

// ==================== Electronic Prescriptions ====================

public sealed class PrescriptionItemInput
{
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
}

public sealed class PrescriptionItemDto
{
    public Guid Id { get; init; }
    public string MedicineName { get; init; } = string.Empty;
    public string? GenericName { get; init; }
    public string? Strength { get; init; }
    public string DosageForm { get; init; } = string.Empty;
    public string Dosage { get; init; } = string.Empty;
    public string Route { get; init; } = string.Empty;
    public string Frequency { get; init; } = string.Empty;
    public int DurationDays { get; init; }
    public int Quantity { get; init; }
    public string? Instructions { get; init; }
    public int DispensedQuantity { get; init; }
}

public sealed class PrescriptionDto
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
    public string PrescriptionNumber { get; init; } = string.Empty;
    public DateTime PrescribedAtUtc { get; init; }
    public PrescriptionStatus Status { get; init; }
    public bool AllergyWarningAcknowledged { get; init; }
    public string? WarningSummary { get; init; }
    public string? Notes { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
    public string? ApprovedBy { get; init; }
    public IReadOnlyList<PrescriptionItemDto> Items { get; init; } = [];
}

public sealed class PrescriptionListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? AdmissionId { get; set; }
    public PrescriptionStatus? Status { get; set; }
}

public sealed class CreatePrescriptionRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? ConsultationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public bool AcknowledgeAllergyWarnings { get; set; }
    public string? Notes { get; set; }
    public List<PrescriptionItemInput> Items { get; set; } = [];
}

public sealed class ApprovePrescriptionRequest
{
    public bool AcknowledgeAllergyWarnings { get; set; }
}

// ==================== Wards, Rooms & Beds ====================

public sealed class WardDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid? DepartmentId { get; init; }
    public string? DepartmentName { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string WardCategory { get; init; } = string.Empty;
    public string? Floor { get; init; }
    public int TotalCapacity { get; init; }
    public int TotalBedsCount { get; init; }
    public int AvailableBedsCount { get; init; }
    public int OccupiedBedsCount { get; init; }
    public bool IsActive { get; init; }
}

public sealed class RoomDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public Guid WardId { get; init; }
    public string WardName { get; init; } = string.Empty;
    public string RoomNumber { get; init; } = string.Empty;
    public string RoomType { get; init; } = string.Empty;
    public decimal DailyCharge { get; init; }
    public bool IsActive { get; init; }
}

public sealed class BedDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid WardId { get; init; }
    public string WardName { get; init; } = string.Empty;
    public Guid? RoomId { get; init; }
    public string? RoomNumber { get; init; }
    public string BedNumber { get; init; } = string.Empty;
    public string BedCategory { get; init; } = string.Empty;
    public decimal DailyRate { get; init; }
    public BedStatus Status { get; init; }
    public Guid? CurrentAdmissionId { get; init; }
    public bool IsActive { get; init; }
}

public sealed class WardListQuery
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public string? WardCategory { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class BedListQuery
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? WardId { get; set; }
    public BedStatus? Status { get; set; }
    public string? BedCategory { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class CreateWardRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string WardCategory { get; set; } = "General Ward";
    public string? Floor { get; set; }
    public int TotalCapacity { get; set; } = 10;
    public string? Description { get; set; }
}

public sealed class CreateRoomRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WardId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = "General";
    public decimal DailyCharge { get; set; }
}

public sealed class CreateBedRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WardId { get; set; }
    public Guid? RoomId { get; set; }
    public string BedNumber { get; set; } = string.Empty;
    public string BedCategory { get; set; } = "General Bed";
    public decimal DailyRate { get; set; }
}

public sealed class UpdateBedStatusRequest
{
    public BedStatus Status { get; set; }
    public string? Notes { get; set; }
}

// ==================== IPD Admissions & Discharge ====================

public sealed class AdmissionDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public Guid? EmergencyCaseId { get; init; }
    public string AdmissionNumber { get; init; } = string.Empty;
    public DateTime AdmissionDateUtc { get; init; }
    public DateOnly? ExpectedDischargeDate { get; init; }
    public AdmissionType AdmissionType { get; init; }
    public AdmissionStatus Status { get; init; }
    public Guid? CurrentWardId { get; init; }
    public string? CurrentWardName { get; init; }
    public Guid? CurrentBedId { get; init; }
    public string? CurrentBedNumber { get; init; }
    public string AdmittingDiagnosis { get; init; } = string.Empty;
    public string? AdmissionNotes { get; init; }
    public string? ApprovedBy { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
    public DateTime? ActualDischargeDateUtc { get; init; }
    public string? DischargedBy { get; init; }
}

public sealed class BedAssignmentDto
{
    public Guid Id { get; init; }
    public Guid WardId { get; init; }
    public string WardName { get; init; } = string.Empty;
    public Guid BedId { get; init; }
    public string BedNumber { get; init; } = string.Empty;
    public DateTime AssignedAtUtc { get; init; }
    public DateTime? ReleasedAtUtc { get; init; }
    public string? TransferReason { get; init; }
    public string? AssignedBy { get; init; }
    public bool IsCurrent { get; init; }
}

public sealed class IpdProgressNoteDto
{
    public Guid Id { get; init; }
    public Guid AdmissionId { get; init; }
    public Guid? DoctorId { get; init; }
    public string? DoctorName { get; init; }
    public DateTime NoteDateUtc { get; init; }
    public string NoteType { get; init; } = string.Empty;
    public string ClinicalSummary { get; init; } = string.Empty;
    public string? Assessment { get; init; }
    public string? Plan { get; init; }
    public string? RecordedBy { get; init; }
}

public sealed class DischargeSummaryDto
{
    public Guid Id { get; init; }
    public Guid AdmissionId { get; init; }
    public string SummaryNumber { get; init; } = string.Empty;
    public bool DoctorCleared { get; init; }
    public string? DoctorClearedBy { get; init; }
    public DateTime? DoctorClearedAtUtc { get; init; }
    public bool NursingCleared { get; init; }
    public string? NursingClearedBy { get; init; }
    public DateTime? NursingClearedAtUtc { get; init; }
    public bool PharmacyCleared { get; init; }
    public string? PharmacyClearedBy { get; init; }
    public DateTime? PharmacyClearedAtUtc { get; init; }
    public bool BillingCleared { get; init; }
    public string? BillingClearedBy { get; init; }
    public DateTime? BillingClearedAtUtc { get; init; }
    public string FinalDiagnosis { get; init; } = string.Empty;
    public string? TreatmentGiven { get; init; }
    public string? ConditionAtDischarge { get; init; }
    public string? DischargeMedicationsSummary { get; init; }
    public string? FollowUpInstructions { get; init; }
    public bool IsFinalized { get; init; }
    public DateTime? FinalizedAtUtc { get; init; }
    public string? FinalizedBy { get; init; }
}

public sealed class AdmissionDetailDto
{
    public AdmissionDto Admission { get; init; } = null!;
    public IReadOnlyList<BedAssignmentDto> BedAssignments { get; init; } = [];
    public IReadOnlyList<IpdProgressNoteDto> ProgressNotes { get; init; } = [];
    public DischargeSummaryDto? DischargeSummary { get; init; }
}

public sealed class AdmissionListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? WardId { get; set; }
    public AdmissionStatus? Status { get; set; }
}

public sealed class CreateAdmissionRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? EmergencyCaseId { get; set; }
    public AdmissionType AdmissionType { get; set; } = AdmissionType.Planned;
    public DateOnly? ExpectedDischargeDate { get; set; }
    public Guid? InitialBedId { get; set; }
    public bool AutoApproveIfAuthorized { get; set; }
    public string AdmittingDiagnosis { get; set; } = string.Empty;
    public string? AdmissionNotes { get; set; }
}

public sealed class AllocateOrTransferBedRequest
{
    public Guid TargetBedId { get; set; }
    public string? TransferReason { get; set; }
}

public sealed class CreateIpdProgressNoteRequest
{
    public Guid? DoctorId { get; set; }
    public string NoteType { get; set; } = "DailyProgress";
    public string ClinicalSummary { get; set; } = string.Empty;
    public string? Assessment { get; set; }
    public string? Plan { get; set; }
}

public sealed class PlanDischargeRequest
{
    public string FinalDiagnosis { get; set; } = string.Empty;
    public string? TreatmentGiven { get; set; }
    public string? ConditionAtDischarge { get; set; }
    public string? DischargeMedicationsSummary { get; set; }
    public string? FollowUpInstructions { get; set; }
}

public sealed class FinalizeDischargeRequest
{
    public string FinalDiagnosis { get; set; } = string.Empty;
    public string? TreatmentGiven { get; set; }
    public string? ConditionAtDischarge { get; set; }
    public string? DischargeMedicationsSummary { get; set; }
    public string? FollowUpInstructions { get; set; }
}

// ==================== Nursing ====================

public sealed class NursingAssignmentDto
{
    public Guid Id { get; init; }
    public Guid AdmissionId { get; init; }
    public Guid NurseUserId { get; init; }
    public string NurseName { get; init; } = string.Empty;
    public string ShiftName { get; init; } = string.Empty;
    public DateTime AssignedFromUtc { get; init; }
    public DateTime? AssignedToUtc { get; init; }
    public bool IsActive { get; init; }
    public string? HandoverNotes { get; init; }
}

public sealed class NursingVitalRecordDto
{
    public Guid Id { get; init; }
    public Guid AdmissionId { get; init; }
    public DateTime RecordedAtUtc { get; init; }
    public decimal? TemperatureCelsius { get; init; }
    public int? SystolicBp { get; init; }
    public int? DiastolicBp { get; init; }
    public int? PulseRate { get; init; }
    public int? RespiratoryRate { get; init; }
    public decimal? SpO2Percent { get; init; }
    public int? IntakeMl { get; init; }
    public int? OutputMl { get; init; }
    public int? PainScore { get; init; }
    public string? FallRiskLevel { get; init; }
    public string? RecordedBy { get; init; }
}

public sealed class NursingNoteDto
{
    public Guid Id { get; init; }
    public Guid AdmissionId { get; init; }
    public string NoteCategory { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public DateTime RecordedAtUtc { get; init; }
    public string? RecordedBy { get; init; }
}

public sealed class MarRecordDto
{
    public Guid Id { get; init; }
    public Guid AdmissionId { get; init; }
    public Guid? PrescriptionItemId { get; init; }
    public string MedicationName { get; init; } = string.Empty;
    public string Dosage { get; init; } = string.Empty;
    public string Route { get; init; } = string.Empty;
    public DateTime ScheduledTimeUtc { get; init; }
    public DateTime? AdministeredAtUtc { get; init; }
    public MarStatus Status { get; init; }
    public string? AdministeredBy { get; init; }
    public string? Notes { get; init; }
}

public sealed class AssignNurseRequest
{
    public Guid NurseUserId { get; set; }
    public string NurseName { get; set; } = string.Empty;
    public string ShiftName { get; set; } = "Day";
    public string? HandoverNotes { get; set; }
}

public sealed class RecordNursingVitalsRequest
{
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
}

public sealed class CreateNursingNoteRequest
{
    public string NoteCategory { get; set; } = "Observation";
    public string Notes { get; set; } = string.Empty;
}

public sealed class ScheduleMarRequest
{
    public Guid? PrescriptionItemId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Route { get; set; } = "Oral";
    public DateTime? ScheduledTimeUtc { get; set; }
    public string? Notes { get; set; }
}

public sealed class ExecuteMarRequest
{
    public MarStatus Status { get; set; } = MarStatus.Administered;
    public string? Notes { get; set; }
}

// ==================== Emergency & Triage ====================

public sealed class TriageAssessmentDto
{
    public Guid Id { get; init; }
    public TriageLevel TriageLevel { get; init; }
    public decimal? TemperatureCelsius { get; init; }
    public int? SystolicBp { get; init; }
    public int? DiastolicBp { get; init; }
    public int? PulseRate { get; init; }
    public int? RespiratoryRate { get; init; }
    public decimal? SpO2Percent { get; init; }
    public string ConsciousnessLevel { get; init; } = string.Empty;
    public string? AllergiesFlagged { get; init; }
    public string? AssessmentNotes { get; init; }
    public DateTime AssessedAtUtc { get; init; }
    public string? AssessedBy { get; init; }
}

public sealed class EmergencyCaseDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid? DepartmentId { get; init; }
    public string? DepartmentName { get; init; }
    public Guid? PatientId { get; init; }
    public string? PatientRegistrationNumber { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string? ContactNumber { get; init; }
    public string EmergencyNumber { get; init; } = string.Empty;
    public DateTime ArrivalDateTimeUtc { get; init; }
    public string ArrivalMode { get; init; } = string.Empty;
    public TriageLevel TriageCategory { get; init; }
    public string ChiefComplaint { get; init; } = string.Empty;
    public Guid? AssignedDoctorId { get; init; }
    public string? AssignedDoctorName { get; init; }
    public Guid? AssignedNurseUserId { get; init; }
    public string? InitialAssessmentNotes { get; init; }
    public string? TreatmentNotes { get; init; }
    public EmergencyStatus Status { get; init; }
    public Guid? LinkedAdmissionId { get; init; }
    public string? OutcomeNotes { get; init; }
    public DateTime? ClosedAtUtc { get; init; }
    public IReadOnlyList<TriageAssessmentDto> TriageAssessments { get; init; } = [];
}

public sealed class EmergencyListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public TriageLevel? TriageCategory { get; set; }
    public EmergencyStatus? Status { get; set; }
}

public sealed class RegisterEmergencyCaseRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public string ArrivalMode { get; set; } = "Walk-In";
    public TriageLevel TriageCategory { get; set; } = TriageLevel.UrgentYellow;
    public string ChiefComplaint { get; set; } = string.Empty;
    public Guid? AssignedDoctorId { get; set; }
    public string? InitialAssessmentNotes { get; set; }
}

public sealed class RecordTriageRequest
{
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
}

public sealed class UpdateEmergencyTreatmentRequest
{
    public Guid? AssignedDoctorId { get; set; }
    public Guid? AssignedNurseUserId { get; set; }
    public EmergencyStatus Status { get; set; } = EmergencyStatus.UnderTreatment;
    public string? TreatmentNotes { get; set; }
}

public sealed class AdmitEmergencyToIpdRequest
{
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? InitialBedId { get; set; }
    public string AdmittingDiagnosis { get; set; } = string.Empty;
    public string? AdmissionNotes { get; set; }
}

public sealed class CloseEmergencyCaseRequest
{
    public EmergencyStatus OutcomeStatus { get; set; } = EmergencyStatus.Discharged;
    public string OutcomeNotes { get; set; } = string.Empty;
}
