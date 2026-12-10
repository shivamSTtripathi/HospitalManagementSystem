using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

// ---- Master Data ----
public sealed record MasterDataCategoryDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsSystemCategory,
    bool IsActive,
    int ValueCount);

public sealed record MasterDataValueDto(
    Guid Id,
    Guid CategoryId,
    string CategoryCode,
    Guid? HospitalId,
    string Code,
    string Name,
    string? Description,
    int DisplayOrder,
    bool IsSystemValue,
    bool IsActive);

public sealed class MasterDataQuery : PagedRequest
{
    public string? CategoryCode { get; set; }
    public Guid? HospitalId { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record CreateMasterDataValueRequest(
    string CategoryCode,
    Guid? HospitalId,
    string Code,
    string Name,
    string? Description = null,
    int DisplayOrder = 0);

public sealed record UpdateMasterDataValueRequest(
    string Name,
    string? Description = null,
    int DisplayOrder = 0,
    bool IsActive = true);

// ---- Hospitals ----
public sealed class HospitalListQuery : PagedRequest
{
    public string? HospitalType { get; set; }
    public bool? IsActive { get; set; }
    public string? City { get; set; }
}

public sealed record HospitalDto(
    Guid Id,
    string Name,
    string Code,
    string? RegistrationNumber,
    string? LicenseNumber,
    string HospitalType,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string ContactNumber,
    string Email,
    string? Website,
    string TimeZoneId,
    string CurrencyCode,
    bool IsActive,
    int BranchCount,
    int DepartmentCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record CreateHospitalRequest(
    string Name,
    string Code,
    string? RegistrationNumber,
    string? LicenseNumber,
    string HospitalType,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string ContactNumber,
    string Email,
    string? Website = null,
    string TimeZoneId = "Asia/Kolkata",
    string CurrencyCode = "INR");

public sealed record UpdateHospitalRequest(
    string Name,
    string? RegistrationNumber,
    string? LicenseNumber,
    string HospitalType,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string ContactNumber,
    string Email,
    string? Website,
    string TimeZoneId,
    string CurrencyCode);

// ---- Branches ----
public sealed class BranchListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public bool? IsActive { get; set; }
    public string? City { get; set; }
}

public sealed record BranchDto(
    Guid Id,
    Guid HospitalId,
    string HospitalName,
    string Name,
    string Code,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string ContactNumber,
    string Email,
    bool IsMainBranch,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record CreateBranchRequest(
    Guid HospitalId,
    string Name,
    string Code,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string ContactNumber,
    string Email,
    bool IsMainBranch = false);

public sealed record UpdateBranchRequest(
    string Name,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string ContactNumber,
    string Email,
    bool IsMainBranch);

// ---- Departments ----
public sealed class DepartmentListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public string? Category { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record DepartmentDto(
    Guid Id,
    Guid HospitalId,
    string HospitalName,
    Guid? BranchId,
    string? BranchName,
    string Name,
    string Code,
    string Category,
    string? Description,
    string? DepartmentHeadName,
    string? ContactNumber,
    string? Email,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record CreateDepartmentRequest(
    Guid HospitalId,
    Guid? BranchId,
    string Name,
    string Code,
    string Category,
    string? Description = null,
    string? DepartmentHeadName = null,
    string? ContactNumber = null,
    string? Email = null);

public sealed record UpdateDepartmentRequest(
    Guid? BranchId,
    string Name,
    string Category,
    string? Description,
    string? DepartmentHeadName,
    string? ContactNumber,
    string? Email);

// ---- Doctors ----
public sealed class DoctorListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Specialization { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record DoctorDepartmentDto(
    Guid DepartmentId,
    string DepartmentName,
    Guid? BranchId,
    string? BranchName,
    bool IsPrimary);

public sealed record DoctorDto(
    Guid Id,
    Guid HospitalId,
    string HospitalName,
    Guid? PrimaryBranchId,
    string? PrimaryBranchName,
    Guid? UserId,
    string DoctorCode,
    string? EmployeeCode,
    string FullName,
    string? Gender,
    DateOnly? DateOfBirth,
    string ContactNumber,
    string Email,
    string MedicalRegistrationNumber,
    string Qualification,
    string Specialization,
    int ExperienceYears,
    decimal ConsultationFee,
    int DefaultSlotDurationMinutes,
    string? Bio,
    StaffEmploymentStatus EmploymentStatus,
    bool IsActive,
    IReadOnlyList<DoctorDepartmentDto> Departments,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record DoctorDepartmentAssignmentInput(Guid DepartmentId, Guid? BranchId, bool IsPrimary);

public sealed record CreateDoctorRequest(
    Guid HospitalId,
    Guid? PrimaryBranchId,
    Guid? UserId,
    string? EmployeeCode,
    string FullName,
    string? Gender,
    DateOnly? DateOfBirth,
    string ContactNumber,
    string Email,
    string MedicalRegistrationNumber,
    string Qualification,
    string Specialization,
    int ExperienceYears,
    decimal ConsultationFee,
    int DefaultSlotDurationMinutes = 15,
    string? Bio = null,
    IReadOnlyList<DoctorDepartmentAssignmentInput>? Departments = null);

public sealed record UpdateDoctorRequest(
    Guid? PrimaryBranchId,
    Guid? UserId,
    string? EmployeeCode,
    string FullName,
    string? Gender,
    DateOnly? DateOfBirth,
    string ContactNumber,
    string Email,
    string MedicalRegistrationNumber,
    string Qualification,
    string Specialization,
    int ExperienceYears,
    decimal ConsultationFee,
    int DefaultSlotDurationMinutes,
    string? Bio,
    StaffEmploymentStatus EmploymentStatus,
    IReadOnlyList<DoctorDepartmentAssignmentInput>? Departments = null);

// ---- Staff ----
public sealed class StaffListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? StaffCategory { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record StaffMemberDto(
    Guid Id,
    Guid HospitalId,
    string HospitalName,
    Guid? BranchId,
    string? BranchName,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? UserId,
    string StaffCode,
    string? EmployeeCode,
    string FullName,
    string ContactNumber,
    string Email,
    string Designation,
    string StaffCategory,
    DateOnly JoiningDate,
    StaffEmploymentStatus EmploymentStatus,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record CreateStaffMemberRequest(
    Guid HospitalId,
    Guid? BranchId,
    Guid? DepartmentId,
    Guid? UserId,
    string? EmployeeCode,
    string FullName,
    string ContactNumber,
    string Email,
    string Designation,
    string StaffCategory,
    DateOnly JoiningDate);

public sealed record UpdateStaffMemberRequest(
    Guid? BranchId,
    Guid? DepartmentId,
    Guid? UserId,
    string? EmployeeCode,
    string FullName,
    string ContactNumber,
    string Email,
    string Designation,
    string StaffCategory,
    DateOnly JoiningDate,
    StaffEmploymentStatus EmploymentStatus);

// ---- Patients ----
public sealed class PatientListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? ContactNumber { get; set; }
    public string? PatientType { get; set; }
    public bool? IsActive { get; set; }
}

public sealed record PatientAddressDto(
    Guid Id,
    string AddressType,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    bool IsPrimary);

public sealed record PatientContactDto(
    Guid Id,
    string ContactPersonName,
    string Relationship,
    string ContactNumber,
    string? AlternateNumber,
    bool IsEmergencyContact,
    bool IsPrimary);

public sealed record PatientDuplicateCandidateDto(
    Guid CandidatePatientId,
    string RegistrationNumber,
    string FullName,
    DateOnly? DateOfBirth,
    string Gender,
    string ContactNumber,
    string MatchReason);

public sealed record PatientDto(
    Guid Id,
    Guid HospitalId,
    string HospitalName,
    Guid? RegisteredBranchId,
    string? RegisteredBranchName,
    Guid? UserId,
    string RegistrationNumber,
    string FullName,
    DateOnly? DateOfBirth,
    int? AgeYears,
    string Gender,
    string? BloodGroup,
    string ContactNumber,
    string? Email,
    string PatientType,
    string RegistrationSource,
    DateTime RegisteredAtUtc,
    string? AdministrativeNotes,
    bool PrivacyConsentAccepted,
    DateTime? ConsentCapturedAtUtc,
    bool IsActive,
    IReadOnlyList<PatientAddressDto> Addresses,
    IReadOnlyList<PatientContactDto> EmergencyContacts,
    IReadOnlyList<PatientDuplicateCandidateDto> PotentialDuplicates);

public sealed record PatientRegistrationResultDto(
    PatientDto Patient,
    bool HasPotentialDuplicates,
    IReadOnlyList<PatientDuplicateCandidateDto> PotentialDuplicates);

public sealed record CreatePatientRequest(
    Guid HospitalId,
    Guid? RegisteredBranchId,
    string FullName,
    DateOnly? DateOfBirth,
    int? AgeYears,
    string Gender,
    string? BloodGroup,
    string ContactNumber,
    string? Email,
    string PatientType,
    string RegistrationSource,
    string? AdministrativeNotes,
    bool PrivacyConsentAccepted,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string EmergencyContactName,
    string EmergencyContactRelationship,
    string EmergencyContactNumber,
    bool ConfirmProceedIfDuplicateDetected = false);

public sealed record UpdatePatientRequest(
    string FullName,
    DateOnly? DateOfBirth,
    int? AgeYears,
    string Gender,
    string? BloodGroup,
    string ContactNumber,
    string? Email,
    string PatientType,
    string? AdministrativeNotes,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PinCode,
    string Country,
    string EmergencyContactName,
    string EmergencyContactRelationship,
    string EmergencyContactNumber);

public sealed record DuplicateReviewDto(
    Guid Id,
    Guid PrimaryPatientId,
    string PrimaryRegistrationNumber,
    string PrimaryPatientName,
    Guid CandidatePatientId,
    string CandidateRegistrationNumber,
    string CandidatePatientName,
    string MatchReason,
    DuplicateReviewStatus Status,
    string? ReviewNotes,
    string? ReviewedBy,
    DateTime? ReviewedAtUtc,
    DateTime CreatedAtUtc);

public sealed record ResolveDuplicateReviewRequest(
    DuplicateReviewStatus Status,
    string ReviewNotes);

public sealed record EntityStatusUpdateRequest(bool IsActive, string? Reason = null);
