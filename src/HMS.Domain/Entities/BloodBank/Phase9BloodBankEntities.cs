using HMS.Domain.Common;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.BloodBank;

public sealed class BloodDonor : HospitalScopedEntity
{
    public string DonorNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string BloodGroup { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = "Male";
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateOnly? LastDonationDate { get; set; }
    public bool IsEligible { get; set; } = true;
    public string? EligibilityNotes { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
}

public sealed class BloodBagInventory : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? BloodDonorId { get; set; }
    public string BagNumber { get; set; } = string.Empty;
    public string BloodGroup { get; set; } = string.Empty;
    public string ComponentType { get; set; } = "Whole Blood";
    public int VolumeMl { get; set; } = 350;
    public DateTime CollectedAtUtc { get; set; } = DateTime.UtcNow;
    public DateOnly ExpiryDate { get; set; }
    public BloodScreeningStatus ScreeningStatus { get; set; } = BloodScreeningStatus.Pending;
    public BloodBagStatus Status { get; set; } = BloodBagStatus.Quarantined;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public BloodDonor? BloodDonor { get; set; }
}

public sealed class BloodTransfusionRecord : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid BloodBagInventoryId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AdmissionId { get; set; }
    public string IssueNumber { get; set; } = string.Empty;
    public string CrossMatchStatus { get; set; } = "Compatible";
    public string? CrossMatchVerifiedBy { get; set; }
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public string? TransfusionReactionNotes { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public BloodBagInventory BloodBagInventory { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Admission? Admission { get; set; }
}
