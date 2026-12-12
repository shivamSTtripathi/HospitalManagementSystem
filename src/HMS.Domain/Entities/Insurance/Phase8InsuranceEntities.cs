using HMS.Domain.Common;
using HMS.Domain.Entities.Billing;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Insurance;

/// <summary>
/// Empaneled insurance carrier, Third-Party Administrator (TPA), or corporate sponsor.
/// </summary>
public sealed class InsuranceProvider : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ProviderType { get; set; } = "Insurance Carrier";
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? PolicyTerms { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
}

/// <summary>
/// Active health insurance policy held by a hospital patient.
/// </summary>
public sealed class PatientInsurancePolicy : HospitalScopedEntity
{
    public Guid PatientId { get; set; }
    public Guid InsuranceProviderId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public string? GroupNumber { get; set; }
    public string? MemberId { get; set; }
    public decimal CoverageLimit { get; set; }
    public decimal CopayPercentage { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
    public bool IsVerified { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public string? VerifiedBy { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public InsuranceProvider InsuranceProvider { get; set; } = null!;
}

/// <summary>
/// Insurance pre-authorization and claim adjudication tracking record.
/// </summary>
public sealed class InsuranceClaim : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public Guid PatientInsurancePolicyId { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid? AdmissionId { get; set; }
    public InsuranceClaimStatus Status { get; set; } = InsuranceClaimStatus.PreAuthRequested;
    public decimal RequestedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public decimal SettledAmount { get; set; }
    public string? PreAuthCode { get; set; }
    public string? QueryNotes { get; set; }
    public string? DenialReason { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? SettledAtUtc { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public PatientInsurancePolicy PatientInsurancePolicy { get; set; } = null!;
    public Invoice? Invoice { get; set; }
    public Admission? Admission { get; set; }
}
