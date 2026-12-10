using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Patients;

/// <summary>
/// Core patient registration record scoped to a hospital with unique registration number and consent tracking.
/// </summary>
public sealed class Patient : HospitalScopedEntity
{
    public Guid? RegisteredBranchId { get; set; }
    public Guid? UserId { get; set; }
    public string RegistrationNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public int? AgeYears { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    public string ContactNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string PatientType { get; set; } = "General";
    public string RegistrationSource { get; set; } = "Walk-In";
    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;
    public string? AdministrativeNotes { get; set; }
    public bool PrivacyConsentAccepted { get; set; }
    public DateTime? ConsentCapturedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch? RegisteredBranch { get; set; }
    public ICollection<PatientAddress> Addresses { get; set; } = [];
    public ICollection<PatientContact> Contacts { get; set; } = [];
}

public sealed class PatientAddress : AuditableEntity
{
    public Guid PatientId { get; set; }
    public string AddressType { get; set; } = "Primary";
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
    public string Country { get; set; } = "India";
    public bool IsPrimary { get; set; } = true;

    public Patient Patient { get; set; } = null!;
}

public sealed class PatientContact : AuditableEntity
{
    public Guid PatientId { get; set; }
    public string ContactPersonName { get; set; } = string.Empty;
    public string Relationship { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string? AlternateNumber { get; set; }
    public bool IsEmergencyContact { get; set; } = true;
    public bool IsPrimary { get; set; } = true;

    public Patient Patient { get; set; } = null!;
}

/// <summary>
/// Records potential duplicate patient candidates flagged during registration for authorized review.
/// Duplicate patient records are never auto-merged.
/// </summary>
public sealed class PatientDuplicateReview : HospitalScopedEntity
{
    public Guid PrimaryPatientId { get; set; }
    public Guid CandidatePatientId { get; set; }
    public string MatchReason { get; set; } = string.Empty;
    public DuplicateReviewStatus Status { get; set; } = DuplicateReviewStatus.PendingReview;
    public string? ReviewNotes { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }

    public Patient PrimaryPatient { get; set; } = null!;
    public Patient CandidatePatient { get; set; } = null!;
}
