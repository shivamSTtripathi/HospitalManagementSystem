using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Web.Models;

public sealed class ClinicalEmrIndexViewModel
{
    public ClinicalRecordListQuery Query { get; set; } = new();
    public PagedResult<ClinicalRecordDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public CreateClinicalRecordRequest Create { get; set; } = new();
}

public sealed class ClinicalEmrDetailsViewModel
{
    public ClinicalRecordDto Record { get; set; } = null!;
    public IReadOnlyList<PatientAllergyDto> PatientAllergies { get; set; } = [];
    public UpdateClinicalRecordRequest UpdateDraft { get; set; } = new();
    public AmendClinicalRecordRequest Amend { get; set; } = new();
}

public sealed class PatientAllergyIndexViewModel
{
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid HospitalId { get; set; }
    public IReadOnlyList<PatientAllergyDto> Allergies { get; set; } = [];
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public CreatePatientAllergyRequest Create { get; set; } = new();
}

public sealed class PrescriptionListViewModel
{
    public PrescriptionListQuery Query { get; set; } = new();
    public PagedResult<PrescriptionDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
}

public sealed class PrescriptionCreateViewModel
{
    public CreatePrescriptionRequest Input { get; set; } = new()
    {
        Items = [new PrescriptionItemInput()]
    };
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
}

public sealed class WardsAndBedsViewModel
{
    public WardListQuery Query { get; set; } = new();
    public BedListQuery BedQuery { get; set; } = new();
    public IReadOnlyList<WardDto> Wards { get; set; } = [];
    public IReadOnlyList<RoomDto> Rooms { get; set; } = [];
    public IReadOnlyList<BedDto> Beds { get; set; } = [];
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public CreateWardRequest CreateWard { get; set; } = new();
    public CreateRoomRequest CreateRoom { get; set; } = new();
    public CreateBedRequest CreateBed { get; set; } = new();
}

public sealed class AdmissionListViewModel
{
    public AdmissionListQuery Query { get; set; } = new();
    public PagedResult<AdmissionDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<WardDto> Wards { get; set; } = [];
}

public sealed class AdmissionCreateViewModel
{
    public CreateAdmissionRequest Input { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<BedDto> AvailableBeds { get; set; } = [];
}

public sealed class AdmissionDetailsViewModel
{
    public AdmissionDetailDto Detail { get; set; } = null!;
    public IReadOnlyList<BedDto> AvailableBeds { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public AllocateOrTransferBedRequest AllocateBed { get; set; } = new();
    public CreateIpdProgressNoteRequest ProgressNote { get; set; } = new();
    public PlanDischargeRequest PlanDischarge { get; set; } = new();
    public FinalizeDischargeRequest FinalizeDischarge { get; set; } = new();
}

public sealed class NursingCareViewModel
{
    public AdmissionDetailDto Admission { get; set; } = null!;
    public IReadOnlyList<NursingAssignmentDto> Assignments { get; set; } = [];
    public IReadOnlyList<NursingVitalRecordDto> Vitals { get; set; } = [];
    public IReadOnlyList<NursingNoteDto> Notes { get; set; } = [];
    public IReadOnlyList<MarRecordDto> MarRecords { get; set; } = [];
    public AssignNurseRequest AssignNurse { get; set; } = new();
    public RecordNursingVitalsRequest RecordVitals { get; set; } = new();
    public CreateNursingNoteRequest AddNote { get; set; } = new();
    public ScheduleMarRequest ScheduleMar { get; set; } = new();
}

public sealed class EmergencyBoardViewModel
{
    public EmergencyListQuery Query { get; set; } = new();
    public PagedResult<EmergencyCaseDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public RegisterEmergencyCaseRequest Register { get; set; } = new();
}

public sealed class EmergencyDetailsViewModel
{
    public EmergencyCaseDto Case { get; set; } = null!;
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<BedDto> AvailableBeds { get; set; } = [];
    public RecordTriageRequest Triage { get; set; } = new();
    public UpdateEmergencyTreatmentRequest Treatment { get; set; } = new();
    public AdmitEmergencyToIpdRequest AdmitToIpd { get; set; } = new();
    public CloseEmergencyCaseRequest Close { get; set; } = new();
}
