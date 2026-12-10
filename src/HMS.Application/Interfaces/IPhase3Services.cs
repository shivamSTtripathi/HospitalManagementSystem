using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Application.Interfaces;

public interface INumberSequenceService
{
    Task<string> NextFormattedNumberAsync(
        Guid hospitalId,
        string sequenceType,
        string prefix,
        string? scopeKey = null,
        int padWidth = 6,
        CancellationToken cancellationToken = default);

    Task<int> NextIntegerSequenceAsync(
        Guid hospitalId,
        string sequenceType,
        string scopeKey,
        CancellationToken cancellationToken = default);
}

public interface IMasterDataService
{
    Task<IReadOnlyList<MasterDataCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<MasterDataValueDto>> GetValuesAsync(MasterDataQuery query, CancellationToken cancellationToken = default);
    Task<MasterDataValueDto> CreateValueAsync(CreateMasterDataValueRequest request, CancellationToken cancellationToken = default);
    Task<MasterDataValueDto> UpdateValueAsync(Guid id, UpdateMasterDataValueRequest request, CancellationToken cancellationToken = default);
    Task DeleteValueAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IHospitalService
{
    Task<PagedResult<HospitalDto>> GetHospitalsAsync(HospitalListQuery query, CancellationToken cancellationToken = default);
    Task<HospitalDto> GetHospitalByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<HospitalDto> CreateHospitalAsync(CreateHospitalRequest request, CancellationToken cancellationToken = default);
    Task<HospitalDto> UpdateHospitalAsync(Guid id, UpdateHospitalRequest request, CancellationToken cancellationToken = default);
    Task SetHospitalStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default);
}

public interface IBranchService
{
    Task<PagedResult<BranchDto>> GetBranchesAsync(BranchListQuery query, CancellationToken cancellationToken = default);
    Task<BranchDto> GetBranchByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BranchDto> CreateBranchAsync(CreateBranchRequest request, CancellationToken cancellationToken = default);
    Task<BranchDto> UpdateBranchAsync(Guid id, UpdateBranchRequest request, CancellationToken cancellationToken = default);
    Task SetBranchStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default);
}

public interface IDepartmentService
{
    Task<PagedResult<DepartmentDto>> GetDepartmentsAsync(DepartmentListQuery query, CancellationToken cancellationToken = default);
    Task<DepartmentDto> GetDepartmentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> UpdateDepartmentAsync(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken = default);
    Task SetDepartmentStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default);
}

public interface IDoctorService
{
    Task<PagedResult<DoctorDto>> GetDoctorsAsync(DoctorListQuery query, CancellationToken cancellationToken = default);
    Task<DoctorDto> GetDoctorByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DoctorDto> CreateDoctorAsync(CreateDoctorRequest request, CancellationToken cancellationToken = default);
    Task<DoctorDto> UpdateDoctorAsync(Guid id, UpdateDoctorRequest request, CancellationToken cancellationToken = default);
    Task SetDoctorStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default);
}

public interface IStaffService
{
    Task<PagedResult<StaffMemberDto>> GetStaffAsync(StaffListQuery query, CancellationToken cancellationToken = default);
    Task<StaffMemberDto> GetStaffByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<StaffMemberDto> CreateStaffAsync(CreateStaffMemberRequest request, CancellationToken cancellationToken = default);
    Task<StaffMemberDto> UpdateStaffAsync(Guid id, UpdateStaffMemberRequest request, CancellationToken cancellationToken = default);
    Task SetStaffStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default);
}

public interface IPatientService
{
    Task<PagedResult<PatientDto>> GetPatientsAsync(PatientListQuery query, CancellationToken cancellationToken = default);
    Task<PatientDto> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PatientDuplicateCandidateDto>> CheckDuplicatesAsync(
        Guid hospitalId,
        string fullName,
        string contactNumber,
        DateOnly? dateOfBirth,
        string? gender,
        CancellationToken cancellationToken = default);
    Task<PatientRegistrationResultDto> RegisterPatientAsync(CreatePatientRequest request, CancellationToken cancellationToken = default);
    Task<PatientDto> UpdatePatientAsync(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken = default);
    Task SetPatientStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<DuplicateReviewDto>> GetDuplicateReviewsAsync(Guid? hospitalId, PagedRequest query, CancellationToken cancellationToken = default);
    Task<DuplicateReviewDto> ResolveDuplicateReviewAsync(Guid reviewId, ResolveDuplicateReviewRequest request, CancellationToken cancellationToken = default);
}
