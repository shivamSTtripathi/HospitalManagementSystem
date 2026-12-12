using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Application.Interfaces;

public interface IClinicalEmrService
{
    Task<IReadOnlyList<PatientAllergyDto>> GetPatientAllergiesAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PatientAllergyDto> AddPatientAllergyAsync(CreatePatientAllergyRequest request, CancellationToken cancellationToken = default);
    Task DeactivatePatientAllergyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<ClinicalRecordDto>> GetClinicalRecordsAsync(ClinicalRecordListQuery query, CancellationToken cancellationToken = default);
    Task<ClinicalRecordDto> GetClinicalRecordByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ClinicalRecordDto> CreateClinicalRecordAsync(CreateClinicalRecordRequest request, CancellationToken cancellationToken = default);
    Task<ClinicalRecordDto> UpdateDraftClinicalRecordAsync(Guid id, UpdateClinicalRecordRequest request, CancellationToken cancellationToken = default);
    Task<ClinicalRecordDto> SignClinicalRecordAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ClinicalRecordDto> AmendClinicalRecordAsync(Guid id, AmendClinicalRecordRequest request, CancellationToken cancellationToken = default);
}

public interface IPrescriptionService
{
    Task<PagedResult<PrescriptionDto>> GetPrescriptionsAsync(PrescriptionListQuery query, CancellationToken cancellationToken = default);
    Task<PrescriptionDto> GetPrescriptionByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PrescriptionDto> CreatePrescriptionAsync(CreatePrescriptionRequest request, CancellationToken cancellationToken = default);
    Task<PrescriptionDto> ApprovePrescriptionAsync(Guid id, ApprovePrescriptionRequest? request, CancellationToken cancellationToken = default);
    Task<PrescriptionDto> CancelPrescriptionAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IWardAndBedService
{
    Task<IReadOnlyList<WardDto>> GetWardsAsync(WardListQuery query, CancellationToken cancellationToken = default);
    Task<WardDto> CreateWardAsync(CreateWardRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomDto>> GetRoomsAsync(Guid hospitalId, Guid? wardId, CancellationToken cancellationToken = default);
    Task<RoomDto> CreateRoomAsync(CreateRoomRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BedDto>> GetBedsAsync(BedListQuery query, CancellationToken cancellationToken = default);
    Task<BedDto> CreateBedAsync(CreateBedRequest request, CancellationToken cancellationToken = default);
    Task<BedDto> UpdateBedStatusAsync(Guid bedId, UpdateBedStatusRequest request, CancellationToken cancellationToken = default);
}

public interface IIpdAdmissionService
{
    Task<PagedResult<AdmissionDto>> GetAdmissionsAsync(AdmissionListQuery query, CancellationToken cancellationToken = default);
    Task<AdmissionDetailDto> GetAdmissionByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdmissionDto> CreateAdmissionAsync(CreateAdmissionRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionDto> ApproveAdmissionAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdmissionDto> AllocateOrTransferBedAsync(Guid admissionId, AllocateOrTransferBedRequest request, CancellationToken cancellationToken = default);
    Task<IpdProgressNoteDto> AddProgressNoteAsync(Guid admissionId, CreateIpdProgressNoteRequest request, CancellationToken cancellationToken = default);
    Task<DischargeSummaryDto> PlanDischargeAsync(Guid admissionId, PlanDischargeRequest request, CancellationToken cancellationToken = default);
    Task<DischargeSummaryDto> GrantDischargeClearanceAsync(Guid admissionId, string clearanceType, CancellationToken cancellationToken = default);
    Task<AdmissionDetailDto> FinalizeDischargeAsync(Guid admissionId, FinalizeDischargeRequest request, CancellationToken cancellationToken = default);
}

public interface INursingService
{
    Task<IReadOnlyList<NursingAssignmentDto>> GetNursingAssignmentsAsync(Guid admissionId, CancellationToken cancellationToken = default);
    Task<NursingAssignmentDto> AssignNurseAsync(Guid admissionId, AssignNurseRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NursingVitalRecordDto>> GetVitalsAsync(Guid admissionId, CancellationToken cancellationToken = default);
    Task<NursingVitalRecordDto> RecordVitalsAsync(Guid admissionId, RecordNursingVitalsRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NursingNoteDto>> GetNursingNotesAsync(Guid admissionId, CancellationToken cancellationToken = default);
    Task<NursingNoteDto> AddNursingNoteAsync(Guid admissionId, CreateNursingNoteRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MarRecordDto>> GetMarRecordsAsync(Guid admissionId, CancellationToken cancellationToken = default);
    Task<MarRecordDto> ScheduleMarAsync(Guid admissionId, ScheduleMarRequest request, CancellationToken cancellationToken = default);
    Task<MarRecordDto> ExecuteMarAsync(Guid marId, ExecuteMarRequest request, CancellationToken cancellationToken = default);
}

public interface IEmergencyService
{
    Task<PagedResult<EmergencyCaseDto>> GetEmergencyCasesAsync(EmergencyListQuery query, CancellationToken cancellationToken = default);
    Task<EmergencyCaseDto> GetEmergencyCaseByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmergencyCaseDto> RegisterEmergencyCaseAsync(RegisterEmergencyCaseRequest request, CancellationToken cancellationToken = default);
    Task<EmergencyCaseDto> RecordTriageAsync(Guid emergencyCaseId, RecordTriageRequest request, CancellationToken cancellationToken = default);
    Task<EmergencyCaseDto> UpdateTreatmentAsync(Guid emergencyCaseId, UpdateEmergencyTreatmentRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionDto> AdmitToIpdAsync(Guid emergencyCaseId, AdmitEmergencyToIpdRequest request, CancellationToken cancellationToken = default);
    Task<EmergencyCaseDto> CloseEmergencyCaseAsync(Guid emergencyCaseId, CloseEmergencyCaseRequest request, CancellationToken cancellationToken = default);
}
