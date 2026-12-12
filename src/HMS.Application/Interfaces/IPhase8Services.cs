using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Application.Interfaces;

public interface IBillingService
{
    Task<IReadOnlyList<TaxConfigurationDto>> GetTaxesAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<TaxConfigurationDto> CreateTaxAsync(CreateTaxConfigurationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BillingPackageDto>> GetPackagesAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<BillingPackageDto> CreatePackageAsync(CreateBillingPackageRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<InvoiceDto>> GetInvoicesAsync(InvoiceListQuery query, CancellationToken cancellationToken = default);
    Task<InvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequest request, CancellationToken cancellationToken = default);
    Task<InvoiceDto> GenerateEncounterInvoiceAsync(GenerateEncounterInvoiceRequest request, CancellationToken cancellationToken = default);
    Task<InvoiceDto> ApplyDiscountAsync(Guid invoiceId, ApplyInvoiceDiscountRequest request, CancellationToken cancellationToken = default);
    Task<InvoiceDto> ApproveInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);
    Task<InvoiceDto> CancelInvoiceAsync(Guid invoiceId, CancelInvoiceRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientDepositDto>> GetPatientDepositsAsync(Guid? hospitalId, Guid? patientId, CancellationToken cancellationToken = default);
    Task<PatientDepositDto> ReceiveDepositAsync(ReceivePatientDepositRequest request, CancellationToken cancellationToken = default);
    Task<InvoiceDto> RecordPaymentAsync(Guid invoiceId, RecordPaymentRequest request, CancellationToken cancellationToken = default);
    Task<PaymentTransactionDto> ProcessRefundAsync(Guid invoiceId, CreateRefundRequest request, CancellationToken cancellationToken = default);
}

public interface IInsuranceService
{
    Task<IReadOnlyList<InsuranceProviderDto>> GetProvidersAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<InsuranceProviderDto> CreateProviderAsync(CreateInsuranceProviderRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientInsurancePolicyDto>> GetPatientPoliciesAsync(Guid? hospitalId, Guid? patientId, CancellationToken cancellationToken = default);
    Task<PatientInsurancePolicyDto> CreatePatientPolicyAsync(CreatePatientInsurancePolicyRequest request, CancellationToken cancellationToken = default);
    Task<PatientInsurancePolicyDto> VerifyPatientPolicyAsync(Guid policyId, CancellationToken cancellationToken = default);

    Task<PagedResult<InsuranceClaimDto>> GetClaimsAsync(InsuranceClaimListQuery query, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> GetClaimByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> CreateClaimOrPreAuthAsync(CreateInsuranceClaimRequest request, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> ApprovePreAuthAsync(Guid claimId, ApprovePreAuthRequest request, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> SubmitClaimAsync(Guid claimId, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> RaiseQueryAsync(Guid claimId, RaiseClaimQueryRequest request, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> ApproveClaimAsync(Guid claimId, ApproveInsuranceClaimRequest request, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> RejectClaimAsync(Guid claimId, RejectInsuranceClaimRequest request, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> SettleClaimAsync(Guid claimId, SettleInsuranceClaimRequest request, CancellationToken cancellationToken = default);
}

public interface IAccountsService
{
    Task<IReadOnlyList<AccountDto>> InitializeDefaultAccountsAsync(Guid hospitalId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AccountDto>> GetAccountsAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<AccountDto> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<JournalEntryDto>> GetJournalEntriesAsync(JournalListQuery query, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostJournalEntryAsync(CreateJournalEntryRequest request, CancellationToken cancellationToken = default);

    Task<TrialBalanceReportDto> GetTrialBalanceAsync(Guid hospitalId, DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken = default);
    Task<FinancialStatementsDto> GetFinancialStatementsAsync(Guid hospitalId, DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken = default);
}
