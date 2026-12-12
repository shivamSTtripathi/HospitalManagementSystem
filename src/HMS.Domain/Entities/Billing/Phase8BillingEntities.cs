using HMS.Domain.Common;
using HMS.Domain.Entities.Diagnostics;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Pharmacy;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Billing;

/// <summary>
/// Hospital-configurable tax rate (e.g. GST / VAT / Service Tax) applied per service category.
/// </summary>
public sealed class TaxConfiguration : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal RatePercentage { get; set; }
    public InvoiceCategory? AppliesToCategory { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
}

/// <summary>
/// Bundled clinical/surgical/health-checkup tariff package definition.
/// </summary>
public sealed class BillingPackage : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public InvoiceCategory Category { get; set; } = InvoiceCategory.Package;
    public decimal PackagePrice { get; set; }
    public Guid? TaxConfigurationId { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public TaxConfiguration? TaxConfiguration { get; set; }
    public ICollection<BillingPackageItem> Items { get; set; } = [];
}

/// <summary>
/// Included service component inside a BillingPackage.
/// </summary>
public sealed class BillingPackageItem : BaseEntity
{
    public Guid BillingPackageId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DefaultQuantity { get; set; } = 1;
    public decimal AllocatedAmount { get; set; }

    public BillingPackage BillingPackage { get; set; } = null!;
}

/// <summary>
/// Master patient financial invoice spanning OPD, IPD, Lab, Radiology, Pharmacy, and Packages.
/// </summary>
public sealed class Invoice : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public InvoiceCategory Category { get; set; }
    public Guid PatientId { get; set; }
    public Guid? OpdRegistrationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? PharmacySaleId { get; set; }
    public Guid? LabOrderId { get; set; }
    public Guid? RadiologyOrderId { get; set; }
    public Guid? BillingPackageId { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateTime InvoiceDateUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueDateUtc { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal BalanceDue { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }
    public string? DiscountApprovedBy { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public OpdRegistration? OpdRegistration { get; set; }
    public Admission? Admission { get; set; }
    public PharmacySale? PharmacySale { get; set; }
    public LabOrder? LabOrder { get; set; }
    public RadiologyOrder? RadiologyOrder { get; set; }
    public BillingPackage? BillingPackage { get; set; }
    public ICollection<InvoiceItem> Items { get; set; } = [];
    public ICollection<PaymentTransaction> Payments { get; set; } = [];
}

/// <summary>
/// Charge line item inside an Invoice with tax and discount breakdown.
/// </summary>
public sealed class InvoiceItem : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public string ServiceType { get; set; } = string.Empty;
    public Guid? ReferenceEntityId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    public decimal TaxRatePercentage { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }

    public Invoice Invoice { get; set; } = null!;
}

/// <summary>
/// Patient advance security deposit wallet applicable against IPD/OPD invoices.
/// </summary>
public sealed class PatientDeposit : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AdmissionId { get; set; }
    public string DepositNumber { get; set; } = string.Empty;
    public decimal InitialAmount { get; set; }
    public decimal RemainingBalance { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ReceivedBy { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Admission? Admission { get; set; }
}

/// <summary>
/// Monetary receipt, advance deposit, deposit application, or authorized patient refund voucher.
/// </summary>
public sealed class PaymentTransaction : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? PatientDepositId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public PaymentTransactionType TransactionType { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public decimal Amount { get; set; }
    public DateTime TransactionDateUtc { get; set; } = DateTime.UtcNow;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public string? ProcessedBy { get; set; }
    public string? ApprovedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Invoice? Invoice { get; set; }
    public Patient Patient { get; set; } = null!;
    public PatientDeposit? PatientDeposit { get; set; }
}
