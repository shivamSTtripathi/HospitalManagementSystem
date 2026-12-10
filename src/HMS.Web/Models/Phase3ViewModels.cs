using System.ComponentModel.DataAnnotations;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;

namespace HMS.Web.Models;

public sealed class HospitalListViewModel
{
    public HospitalListQuery Query { get; set; } = new();
    public PagedResult<HospitalDto> Result { get; set; } = new();
}

public sealed class HospitalFormViewModel
{
    public Guid? Id { get; set; }
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string Code { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string? LicenseNumber { get; set; }
    [Required] public string HospitalType { get; set; } = "Multi-Specialty Hospital";
    [Required] public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string PinCode { get; set; } = string.Empty;
    [Required] public string Country { get; set; } = "India";
    [Required] public string ContactNumber { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    public string? Website { get; set; }
    [Required] public string TimeZoneId { get; set; } = "Asia/Kolkata";
    [Required] public string CurrencyCode { get; set; } = "INR";
    public IReadOnlyList<MasterDataValueDto> HospitalTypes { get; set; } = [];
}

public sealed class BranchListViewModel
{
    public BranchListQuery Query { get; set; } = new();
    public PagedResult<BranchDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
}

public sealed class BranchFormViewModel
{
    public Guid? Id { get; set; }
    [Required] public Guid HospitalId { get; set; }
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string Code { get; set; } = string.Empty;
    [Required] public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string PinCode { get; set; } = string.Empty;
    [Required] public string Country { get; set; } = "India";
    [Required] public string ContactNumber { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    public bool IsMainBranch { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
}

public sealed class DepartmentListViewModel
{
    public DepartmentListQuery Query { get; set; } = new();
    public PagedResult<DepartmentDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
}

public sealed class DepartmentFormViewModel
{
    public Guid? Id { get; set; }
    [Required] public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string Code { get; set; } = string.Empty;
    [Required] public string Category { get; set; } = "Clinical";
    public string? Description { get; set; }
    public string? DepartmentHeadName { get; set; }
    public string? ContactNumber { get; set; }
    [EmailAddress] public string? Email { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> Categories { get; set; } = [];
}

public sealed class DoctorListViewModel
{
    public DoctorListQuery Query { get; set; } = new();
    public PagedResult<DoctorDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
}

public sealed class DoctorFormViewModel
{
    public Guid? Id { get; set; }
    [Required] public Guid HospitalId { get; set; }
    public Guid? PrimaryBranchId { get; set; }
    public Guid? UserId { get; set; }
    public string? EmployeeCode { get; set; }
    [Required, MaxLength(200)] public string FullName { get; set; } = string.Empty;
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    [Required] public string ContactNumber { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string MedicalRegistrationNumber { get; set; } = string.Empty;
    [Required, MaxLength(250)] public string Qualification { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Specialization { get; set; } = string.Empty;
    [Range(0, 75)] public int ExperienceYears { get; set; }
    [Range(0, 1000000)] public decimal ConsultationFee { get; set; }
    [Range(5, 180)] public int DefaultSlotDurationMinutes { get; set; } = 15;
    public string? Bio { get; set; }
    public StaffEmploymentStatus EmploymentStatus { get; set; } = StaffEmploymentStatus.Active;
    public List<Guid> SelectedDepartmentIds { get; set; } = [];
    public Guid? PrimaryDepartmentId { get; set; }

    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> Specializations { get; set; } = [];
}

public sealed class StaffListViewModel
{
    public StaffListQuery Query { get; set; } = new();
    public PagedResult<StaffMemberDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
}

public sealed class StaffFormViewModel
{
    public Guid? Id { get; set; }
    [Required] public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? UserId { get; set; }
    public string? EmployeeCode { get; set; }
    [Required, MaxLength(200)] public string FullName { get; set; } = string.Empty;
    [Required] public string ContactNumber { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Designation { get; set; } = string.Empty;
    [Required] public string StaffCategory { get; set; } = string.Empty;
    public DateOnly JoiningDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public StaffEmploymentStatus EmploymentStatus { get; set; } = StaffEmploymentStatus.Active;

    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> Categories { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> Designations { get; set; } = [];
}

public sealed class PatientListViewModel
{
    public PatientListQuery Query { get; set; } = new();
    public PagedResult<PatientDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
}

public sealed class PatientRegisterViewModel
{
    [Required] public Guid HospitalId { get; set; }
    public Guid? RegisteredBranchId { get; set; }
    [Required, MaxLength(200)] public string FullName { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public int? AgeYears { get; set; }
    [Required] public string Gender { get; set; } = "Male";
    public string? BloodGroup { get; set; }
    [Required] public string ContactNumber { get; set; } = string.Empty;
    [EmailAddress] public string? Email { get; set; }
    [Required] public string PatientType { get; set; } = "General";
    [Required] public string RegistrationSource { get; set; } = "Walk-In";
    public string? AdministrativeNotes { get; set; }
    public bool PrivacyConsentAccepted { get; set; }
    [Required] public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string PinCode { get; set; } = string.Empty;
    [Required] public string Country { get; set; } = "India";
    [Required] public string EmergencyContactName { get; set; } = string.Empty;
    [Required] public string EmergencyContactRelationship { get; set; } = string.Empty;
    [Required] public string EmergencyContactNumber { get; set; } = string.Empty;
    public bool ConfirmProceedIfDuplicateDetected { get; set; }

    public IReadOnlyList<PatientDuplicateCandidateDto> DetectedDuplicates { get; set; } = [];
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> Genders { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> BloodGroups { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> PatientTypes { get; set; } = [];
}

public sealed class PatientEditViewModel
{
    public Guid Id { get; set; }
    public string RegistrationNumber { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string FullName { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public int? AgeYears { get; set; }
    [Required] public string Gender { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    [Required] public string ContactNumber { get; set; } = string.Empty;
    [EmailAddress] public string? Email { get; set; }
    [Required] public string PatientType { get; set; } = string.Empty;
    public string? AdministrativeNotes { get; set; }
    [Required] public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string PinCode { get; set; } = string.Empty;
    [Required] public string Country { get; set; } = "India";
    [Required] public string EmergencyContactName { get; set; } = string.Empty;
    [Required] public string EmergencyContactRelationship { get; set; } = string.Empty;
    [Required] public string EmergencyContactNumber { get; set; } = string.Empty;

    public IReadOnlyList<MasterDataValueDto> Genders { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> BloodGroups { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> PatientTypes { get; set; } = [];
}

public sealed class MasterDataPageViewModel
{
    public MasterDataQuery Query { get; set; } = new();
    public IReadOnlyList<MasterDataCategoryDto> Categories { get; set; } = [];
    public PagedResult<MasterDataValueDto> Values { get; set; } = new();
    public CreateMasterDataValueRequest NewValue { get; set; } = new("HOSPITAL_TYPE", null, string.Empty, string.Empty);
}
