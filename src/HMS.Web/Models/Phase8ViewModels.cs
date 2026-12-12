using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;

namespace HMS.Web.Models;

public sealed class BillingIndexViewModel
{
    public InvoiceListQuery Query { get; set; } = new();
    public PagedResult<InvoiceDto> Invoices { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<TaxConfigurationDto> Taxes { get; set; } = [];
    public IReadOnlyList<BillingPackageDto> Packages { get; set; } = [];
    public IReadOnlyList<PatientDepositDto> Deposits { get; set; } = [];
    public CreateInvoiceRequest CreateInvoice { get; set; } = new();
    public ReceivePatientDepositRequest ReceiveDeposit { get; set; } = new();
}

public sealed class BillingConfigViewModel
{
    public Guid? HospitalId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<TaxConfigurationDto> Taxes { get; set; } = [];
    public IReadOnlyList<BillingPackageDto> Packages { get; set; } = [];
    public CreateTaxConfigurationRequest CreateTax { get; set; } = new();
    public CreateBillingPackageRequest CreatePackage { get; set; } = new();
}

public sealed class BillingInvoiceDetailsViewModel
{
    public InvoiceDto Invoice { get; set; } = new();
    public IReadOnlyList<PatientDepositDto> AvailableDeposits { get; set; } = [];
}

public sealed class InsuranceIndexViewModel
{
    public InsuranceClaimListQuery Query { get; set; } = new();
    public PagedResult<InsuranceClaimDto> Claims { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<InsuranceProviderDto> Providers { get; set; } = [];
    public IReadOnlyList<PatientInsurancePolicyDto> Policies { get; set; } = [];
    public IReadOnlyList<InvoiceDto> OpenInvoices { get; set; } = [];
    public CreateInsuranceProviderRequest CreateProvider { get; set; } = new();
    public CreatePatientInsurancePolicyRequest CreatePolicy { get; set; } = new();
    public CreateInsuranceClaimRequest CreateClaim { get; set; } = new();
}

public sealed class AccountsIndexViewModel
{
    public Guid? HospitalId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<AccountDto> Accounts { get; set; } = [];
    public PagedResult<JournalEntryDto> Journals { get; set; } = new();
    public TrialBalanceReportDto? TrialBalance { get; set; }
    public FinancialStatementsDto? Statements { get; set; }
    public CreateAccountRequest CreateAccount { get; set; } = new();
    public CreateJournalEntryRequest PostJournal { get; set; } = new();
}
