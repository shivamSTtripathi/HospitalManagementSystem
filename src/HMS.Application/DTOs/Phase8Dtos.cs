using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

// ==================== Billing & Payments ====================

public sealed class TaxConfigurationDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal RatePercentage { get; init; }
    public InvoiceCategory? AppliesToCategory { get; init; }
    public bool IsDefault { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateTaxConfigurationRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal RatePercentage { get; set; }
    public InvoiceCategory? AppliesToCategory { get; set; }
    public bool IsDefault { get; set; }
}

public sealed class BillingPackageItemDto
{
    public Guid Id { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int DefaultQuantity { get; init; }
    public decimal AllocatedAmount { get; init; }
}

public sealed class BillingPackageDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public InvoiceCategory Category { get; init; }
    public decimal PackagePrice { get; init; }
    public Guid? TaxConfigurationId { get; init; }
    public string? TaxName { get; init; }
    public decimal? TaxRatePercentage { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; }
    public IReadOnlyList<BillingPackageItemDto> Items { get; init; } = [];
}

public sealed class BillingPackageItemInput
{
    public string ServiceCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DefaultQuantity { get; set; } = 1;
    public decimal AllocatedAmount { get; set; }
}

public sealed class CreateBillingPackageRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public InvoiceCategory Category { get; set; } = InvoiceCategory.Package;
    public decimal PackagePrice { get; set; }
    public Guid? TaxConfigurationId { get; set; }
    public string? Description { get; set; }
    public List<BillingPackageItemInput> Items { get; set; } = [];
}

public sealed class InvoiceItemDto
{
    public Guid Id { get; init; }
    public string ServiceType { get; init; } = string.Empty;
    public Guid? ReferenceEntityId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TaxRatePercentage { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed class PaymentTransactionDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public Guid? InvoiceId { get; init; }
    public Guid PatientId { get; init; }
    public Guid? PatientDepositId { get; init; }
    public string ReceiptNumber { get; init; } = string.Empty;
    public PaymentTransactionType TransactionType { get; init; }
    public PaymentMethod PaymentMethod { get; init; }
    public decimal Amount { get; init; }
    public DateTime TransactionDateUtc { get; init; }
    public string? ReferenceNumber { get; init; }
    public string? Notes { get; init; }
    public string? ProcessedBy { get; init; }
    public string? ApprovedBy { get; init; }
}

public sealed class InvoiceDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public string InvoiceNumber { get; init; } = string.Empty;
    public InvoiceCategory Category { get; init; }
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public Guid? OpdRegistrationId { get; init; }
    public Guid? AdmissionId { get; init; }
    public Guid? PharmacySaleId { get; init; }
    public Guid? LabOrderId { get; init; }
    public Guid? RadiologyOrderId { get; init; }
    public Guid? BillingPackageId { get; init; }
    public InvoiceStatus Status { get; init; }
    public DateTime InvoiceDateUtc { get; init; }
    public DateTime? DueDateUtc { get; init; }
    public decimal SubTotal { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal PaidAmount { get; init; }
    public decimal RefundedAmount { get; init; }
    public decimal BalanceDue { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
    public string? ApprovedBy { get; init; }
    public string? DiscountApprovedBy { get; init; }
    public string? CancellationReason { get; init; }
    public string? Notes { get; init; }
    public IReadOnlyList<InvoiceItemDto> Items { get; init; } = [];
    public IReadOnlyList<PaymentTransactionDto> Payments { get; init; } = [];
}

public sealed class InvoiceListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? PatientId { get; set; }
    public InvoiceCategory? Category { get; set; }
    public InvoiceStatus? Status { get; set; }
}

public sealed class InvoiceLineInput
{
    public string ServiceType { get; set; } = "Service";
    public Guid? ReferenceEntityId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    public decimal TaxRatePercentage { get; set; }
}

public sealed class CreateInvoiceRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid PatientId { get; set; }
    public InvoiceCategory Category { get; set; } = InvoiceCategory.OPD;
    public Guid? OpdRegistrationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? PharmacySaleId { get; set; }
    public Guid? LabOrderId { get; set; }
    public Guid? RadiologyOrderId { get; set; }
    public Guid? BillingPackageId { get; set; }
    public Guid? TaxConfigurationId { get; set; }
    public DateTime? DueDateUtc { get; set; }
    public string? Notes { get; set; }
    public List<InvoiceLineInput> Items { get; set; } = [];
}

public sealed class GenerateEncounterInvoiceRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid PatientId { get; set; }
    public InvoiceCategory Category { get; set; }
    public Guid? OpdRegistrationId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? LabOrderId { get; set; }
    public Guid? RadiologyOrderId { get; set; }
    public Guid? PharmacySaleId { get; set; }
    public Guid? TaxConfigurationId { get; set; }
    public string? Notes { get; set; }
}

public sealed class ApplyInvoiceDiscountRequest
{
    public decimal DiscountAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class CancelInvoiceRequest
{
    public string Reason { get; set; } = string.Empty;
}

public sealed class PatientDepositDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public Guid? AdmissionId { get; init; }
    public string DepositNumber { get; init; } = string.Empty;
    public decimal InitialAmount { get; init; }
    public decimal RemainingBalance { get; init; }
    public PaymentMethod PaymentMethod { get; init; }
    public string? ReferenceNumber { get; init; }
    public DateTime ReceivedAtUtc { get; init; }
    public string? ReceivedBy { get; init; }
}

public sealed class ReceivePatientDepositRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AdmissionId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

public sealed class RecordPaymentRequest
{
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public decimal Amount { get; set; }
    public Guid? PatientDepositId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

public sealed class CreateRefundRequest
{
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;
    public string Reason { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
}

// ==================== Insurance & TPA ====================

public sealed class InsuranceProviderDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ProviderType { get; init; } = string.Empty;
    public string? ContactPerson { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? PolicyTerms { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateInsuranceProviderRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ProviderType { get; set; } = "Insurance Carrier";
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? PolicyTerms { get; set; }
}

public sealed class PatientInsurancePolicyDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public Guid InsuranceProviderId { get; init; }
    public string ProviderName { get; init; } = string.Empty;
    public string PolicyNumber { get; init; } = string.Empty;
    public string? GroupNumber { get; init; }
    public string? MemberId { get; init; }
    public decimal CoverageLimit { get; init; }
    public decimal CopayPercentage { get; init; }
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
    public bool IsVerified { get; init; }
    public DateTime? VerifiedAtUtc { get; init; }
    public string? VerifiedBy { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreatePatientInsurancePolicyRequest
{
    public Guid HospitalId { get; set; }
    public Guid PatientId { get; set; }
    public Guid InsuranceProviderId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public string? GroupNumber { get; set; }
    public string? MemberId { get; set; }
    public decimal CoverageLimit { get; set; }
    public decimal CopayPercentage { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
}

public sealed class InsuranceClaimDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public string ClaimNumber { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public Guid PatientInsurancePolicyId { get; init; }
    public string PolicyNumber { get; init; } = string.Empty;
    public string ProviderName { get; init; } = string.Empty;
    public Guid? InvoiceId { get; init; }
    public string? InvoiceNumber { get; init; }
    public Guid? AdmissionId { get; init; }
    public InsuranceClaimStatus Status { get; init; }
    public decimal RequestedAmount { get; init; }
    public decimal ApprovedAmount { get; init; }
    public decimal SettledAmount { get; init; }
    public string? PreAuthCode { get; init; }
    public string? QueryNotes { get; init; }
    public string? DenialReason { get; init; }
    public DateTime SubmittedAtUtc { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
    public string? ApprovedBy { get; init; }
    public DateTime? SettledAtUtc { get; init; }
    public string? Notes { get; init; }
}

public sealed class InsuranceClaimListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? PatientId { get; set; }
    public InsuranceClaimStatus? Status { get; set; }
}

public sealed class CreateInsuranceClaimRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid PatientId { get; set; }
    public Guid PatientInsurancePolicyId { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid? AdmissionId { get; set; }
    public decimal RequestedAmount { get; set; }
    public bool DirectClaimWithoutPreAuth { get; set; }
    public string? Notes { get; set; }
}

public sealed class ApprovePreAuthRequest
{
    public string PreAuthCode { get; set; } = string.Empty;
    public decimal ApprovedAmount { get; set; }
    public string? Notes { get; set; }
}

public sealed class RaiseClaimQueryRequest
{
    public string QueryNotes { get; set; } = string.Empty;
}

public sealed class ApproveInsuranceClaimRequest
{
    public decimal ApprovedAmount { get; set; }
    public string? Notes { get; set; }
}

public sealed class RejectInsuranceClaimRequest
{
    public string DenialReason { get; set; } = string.Empty;
}

public sealed class SettleInsuranceClaimRequest
{
    public decimal SettledAmount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

// ==================== Accounts & General Ledger ====================

public sealed class AccountDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public AccountType AccountType { get; init; }
    public Guid? ParentAccountId { get; init; }
    public bool IsSystemAccount { get; init; }
    public bool IsActive { get; init; }
    public decimal CurrentNetBalance { get; init; }
}

public sealed class CreateAccountRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public Guid? ParentAccountId { get; set; }
}

public sealed class JournalEntryLineDto
{
    public Guid Id { get; init; }
    public Guid AccountId { get; init; }
    public string AccountCode { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
    public AccountType AccountType { get; init; }
    public decimal DebitAmount { get; init; }
    public decimal CreditAmount { get; init; }
    public string? Description { get; init; }
}

public sealed class JournalEntryDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid? BranchId { get; init; }
    public string JournalNumber { get; init; } = string.Empty;
    public DateTime EntryDateUtc { get; init; }
    public string? ReferenceType { get; init; }
    public Guid? ReferenceId { get; init; }
    public string? ReferenceNumber { get; init; }
    public string Description { get; init; } = string.Empty;
    public JournalEntryStatus Status { get; init; }
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public DateTime? PostedAtUtc { get; init; }
    public string? PostedBy { get; init; }
    public IReadOnlyList<JournalEntryLineDto> Lines { get; init; } = [];
}

public sealed class JournalListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public string? ReferenceType { get; set; }
}

public sealed class JournalLineInput
{
    public Guid AccountId { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }
}

public sealed class CreateJournalEntryRequest
{
    public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public DateTime? EntryDateUtc { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public List<JournalLineInput> Lines { get; set; } = [];
}

public sealed class TrialBalanceRowDto
{
    public Guid AccountId { get; init; }
    public string AccountCode { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
    public AccountType AccountType { get; init; }
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public decimal DebitBalance { get; init; }
    public decimal CreditBalance { get; init; }
}

public sealed class TrialBalanceReportDto
{
    public Guid HospitalId { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public decimal GrandTotalDebit { get; init; }
    public decimal GrandTotalCredit { get; init; }
    public bool IsBalanced { get; init; }
    public IReadOnlyList<TrialBalanceRowDto> Rows { get; init; } = [];
}

public sealed class FinancialStatementsDto
{
    public Guid HospitalId { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public decimal TotalRevenue { get; init; }
    public decimal TotalExpense { get; init; }
    public decimal NetIncome { get; init; }
    public decimal TotalAssets { get; init; }
    public decimal TotalLiabilities { get; init; }
    public decimal TotalEquityIncludingNetIncome { get; init; }
    public decimal TotalBilledAmount { get; init; }
    public decimal TotalCollectedAmount { get; init; }
    public decimal TotalRefundedAmount { get; init; }
    public decimal TotalOutstandingReceivables { get; init; }
}
