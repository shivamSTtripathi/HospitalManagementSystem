using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;
using HMS.Infrastructure.Persistence;
using HMS.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HMS.Tests.Integration;

[Collection(HmsIntegrationCollection.Name)]
public sealed class Phase8BillingInsuranceAccountsTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase8BillingInsuranceAccountsTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Phase8_BillingDepositsInsuranceClaimsAndBalancedDoubleEntryAccounts_EndToEnd_ShouldWork()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        var h1 = await CreateHospitalAsync(superClient, "Phase8 Finance Hospital", "P8HOSP1");
        var h2 = await CreateHospitalAsync(superClient, "Phase8 Remote Hospital", "P8HOSP2");

        var b1 = await CreateBranchAsync(superClient, h1.Id, "Billing & Accounts Tower", "P8B1A");
        var b2 = await CreateBranchAsync(superClient, h2.Id, "Remote Tower", "P8B2A");

        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var recepRoleId = await GetRoleIdAsync("Receptionist");
        var patRegRoleId = await GetRoleIdAsync("Patient Registration Officer");
        var billExecRoleId = await GetRoleIdAsync("Billing Executive");
        var cashierRoleId = await GetRoleIdAsync("Cashier");
        var finMgrRoleId = await GetRoleIdAsync("Finance Manager");
        var insCoordRoleId = await GetRoleIdAsync("Insurance Coordinator");
        var clmMgrRoleId = await GetRoleIdAsync("Claims Manager");
        var acctRoleId = await GetRoleIdAsync("Accountant");

        _ = await CreateUserAsync(superClient, "p8_admin_h1", "p8.admin1@hms.local", "P8 H1 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h1.Id, null);
        _ = await CreateUserAsync(superClient, "p8_admin_h2", "p8.admin2@hms.local", "P8 H2 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h2.Id, null);
        _ = await CreateUserAsync(superClient, "p8_recep_h1", "p8.recep1@hms.local", "P8 Recep", UserPortalType.Staff, [recepRoleId, patRegRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p8_bill_h1", "p8.bill1@hms.local", "Billing Exec Kavita", UserPortalType.Staff, [billExecRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p8_cash_h1", "p8.cash1@hms.local", "Cashier Mohan", UserPortalType.Staff, [cashierRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p8_fin_h1", "p8.fin1@hms.local", "Finance Mgr Arjun", UserPortalType.Staff, [finMgrRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p8_ins_h1", "p8.ins1@hms.local", "Ins Coord Priya", UserPortalType.Staff, [insCoordRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p8_clm_h1", "p8.clm1@hms.local", "Claims Mgr Sanjay", UserPortalType.Staff, [clmMgrRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p8_acct_h1", "p8.acct1@hms.local", "Accountant Nisha", UserPortalType.Staff, [acctRoleId], h1.Id, b1.Id);

        var admin2Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p8_admin_h2", "StrongPass@2026!");
        var recepClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p8_recep_h1", "StrongPass@2026!");
        var billExecClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p8_bill_h1", "StrongPass@2026!");
        var cashierClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p8_cash_h1", "StrongPass@2026!");
        var finMgrClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p8_fin_h1", "StrongPass@2026!");
        var insCoordClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p8_ins_h1", "StrongPass@2026!");
        var claimsMgrClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p8_clm_h1", "StrongPass@2026!");
        var acctClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p8_acct_h1", "StrongPass@2026!");

        var p1 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Devika Menon", "9824400001");

        // 1. TAX & PACKAGE CONFIG RBAC + DRAFT INVOICE -> DISCOUNT GOVERNANCE -> APPROVAL
        (await billExecClient.PostAsJsonAsync("/api/v1/billing/taxes", new CreateTaxConfigurationRequest
        {
            HospitalId = h1.Id, Code = "UNAUTH", Name = "Blocked Tax", RatePercentage = 5m
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var taxResp = await finMgrClient.PostAsJsonAsync("/api/v1/billing/taxes", new CreateTaxConfigurationRequest
        {
            HospitalId = h1.Id,
            Code = "GST5",
            Name = "Healthcare GST 5%",
            RatePercentage = 5.00m,
            IsDefault = true
        });
        taxResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var gst5 = (await taxResp.Content.ReadFromJsonAsync<ApiResponse<TaxConfigurationDto>>())!.Data!;

        var invResp = await billExecClient.PostAsJsonAsync("/api/v1/billing/invoices", new CreateInvoiceRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            PatientId = p1.Id,
            Category = InvoiceCategory.IPD,
            TaxConfigurationId = gst5.Id,
            Items =
            [
                new InvoiceLineInput { ServiceType = "Surgery", ServiceCode = "SRG-101", Description = "Laparoscopic Procedure", Quantity = 1m, UnitPrice = 2000m }
            ]
        });
        invResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var invoice = (await invResp.Content.ReadFromJsonAsync<ApiResponse<InvoiceDto>>())!.Data!;
        invoice.TotalAmount.Should().Be(2100.00m);

        // Cashier cannot create invoices (403) and BillingExec cannot approve discounts (403)
        (await cashierClient.PostAsJsonAsync("/api/v1/billing/invoices", new CreateInvoiceRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, PatientId = p1.Id,
            Items = [new InvoiceLineInput { ServiceCode = "X", Description = "Blocked", UnitPrice = 100m }]
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await billExecClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/discount", new ApplyInvoiceDiscountRequest
        {
            DiscountAmount = 200m, Reason = "Unauthorized discount"
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Finance Manager approves 200.00 discount -> taxable base 1800 + 5% (90) = 1890.00
        var discResp = await finMgrClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/discount", new ApplyInvoiceDiscountRequest
        {
            DiscountAmount = 200.00m,
            Reason = "Senior citizen welfare concession"
        });
        discResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var discounted = (await discResp.Content.ReadFromJsonAsync<ApiResponse<InvoiceDto>>())!.Data!;
        discounted.TotalAmount.Should().Be(1890.00m);
        discounted.TaxAmount.Should().Be(90.00m);

        // Draft invoice blocks payments (409) until approved
        (await cashierClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/payments", new RecordPaymentRequest
        {
            PaymentMethod = PaymentMethod.Cash, Amount = 500m
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await billExecClient.PostAsync($"/api/v1/billing/invoices/{invoice.Id}/approve", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        // 2. ADVANCE DEPOSIT + MULTI-TENDER PAYMENT + OVERPAYMENT GUARD
        var depResp = await cashierClient.PostAsJsonAsync("/api/v1/billing/deposits", new ReceivePatientDepositRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            PatientId = p1.Id,
            Amount = 1000.00m,
            PaymentMethod = PaymentMethod.UPI,
            ReferenceNumber = "UPI-88291"
        });
        depResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var deposit = (await depResp.Content.ReadFromJsonAsync<ApiResponse<PatientDepositDto>>())!.Data!;

        // Apply 1000.00 deposit + 500.00 Card = 1500.00 paid; remaining = 390.00
        (await cashierClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/payments", new RecordPaymentRequest
        {
            PaymentMethod = PaymentMethod.AdvanceDeposit,
            PatientDepositId = deposit.Id,
            Amount = 1000.00m
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        var cardResp = await cashierClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/payments", new RecordPaymentRequest
        {
            PaymentMethod = PaymentMethod.Card,
            Amount = 500.00m,
            ReferenceNumber = "VISA-4412"
        });
        cardResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var partialInv = (await cardResp.Content.ReadFromJsonAsync<ApiResponse<InvoiceDto>>())!.Data!;
        partialInv.Status.Should().Be(InvoiceStatus.PartiallyPaid);
        partialInv.BalanceDue.Should().Be(390.00m);

        // Overpayment (> 390.00) blocked with 409 Conflict
        (await cashierClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/payments", new RecordPaymentRequest
        {
            PaymentMethod = PaymentMethod.Cash, Amount = 400.00m
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 3. INSURANCE PROVIDER -> POLICY VERIFICATION -> PRE-AUTH -> CLAIM -> APPROVAL -> SETTLEMENT
        var provResp = await insCoordClient.PostAsJsonAsync("/api/v1/insurance/providers", new CreateInsuranceProviderRequest
        {
            HospitalId = h1.Id,
            Code = "TPA-HDFC",
            Name = "HDFC ERGO Health TPA",
            ProviderType = "Insurance Carrier",
            PolicyTerms = "30 Days"
        });
        provResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var provider = (await provResp.Content.ReadFromJsonAsync<ApiResponse<InsuranceProviderDto>>())!.Data!;

        var polResp = await insCoordClient.PostAsJsonAsync("/api/v1/insurance/policies", new CreatePatientInsurancePolicyRequest
        {
            HospitalId = h1.Id,
            PatientId = p1.Id,
            InsuranceProviderId = provider.Id,
            PolicyNumber = "HDFC-2026-771",
            CoverageLimit = 100000m,
            CopayPercentage = 10m,
            ValidFrom = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30)),
            ValidTo = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(300))
        });
        polResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var policy = (await polResp.Content.ReadFromJsonAsync<ApiResponse<PatientInsurancePolicyDto>>())!.Data!;

        // Unverified policy cannot initiate pre-auth (409)
        (await insCoordClient.PostAsJsonAsync("/api/v1/insurance/claims", new CreateInsuranceClaimRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, PatientId = p1.Id, PatientInsurancePolicyId = policy.Id,
            InvoiceId = invoice.Id, RequestedAmount = 390.00m
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await insCoordClient.PostAsync($"/api/v1/insurance/policies/{policy.Id}/verify", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var claimResp = await insCoordClient.PostAsJsonAsync("/api/v1/insurance/claims", new CreateInsuranceClaimRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, PatientId = p1.Id, PatientInsurancePolicyId = policy.Id,
            InvoiceId = invoice.Id, RequestedAmount = 390.00m
        });
        claimResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var claim = (await claimResp.Content.ReadFromJsonAsync<ApiResponse<InsuranceClaimDto>>())!.Data!;

        // Coordinator cannot approve Pre-Auth (403); Claims Manager approves Pre-Auth & Claim
        (await insCoordClient.PostAsJsonAsync($"/api/v1/insurance/claims/{claim.Id}/pre-auth/approve", new ApprovePreAuthRequest
        {
            PreAuthCode = "PA-999", ApprovedAmount = 390.00m
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await claimsMgrClient.PostAsJsonAsync($"/api/v1/insurance/claims/{claim.Id}/pre-auth/approve", new ApprovePreAuthRequest
        {
            PreAuthCode = "PA-HDFC-01", ApprovedAmount = 390.00m
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        (await insCoordClient.PostAsync($"/api/v1/insurance/claims/{claim.Id}/submit", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await claimsMgrClient.PostAsJsonAsync($"/api/v1/insurance/claims/{claim.Id}/approve", new ApproveInsuranceClaimRequest
        {
            ApprovedAmount = 390.00m
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        var settleResp = await finMgrClient.PostAsJsonAsync($"/api/v1/insurance/claims/{claim.Id}/settle", new SettleInsuranceClaimRequest
        {
            SettledAmount = 390.00m,
            ReferenceNumber = "NEFT-HDFC-55"
        });
        settleResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var paidInv = (await (await billExecClient.GetAsync($"/api/v1/billing/invoices/{invoice.Id}"))
            .Content.ReadFromJsonAsync<ApiResponse<InvoiceDto>>())!.Data!;
        paidInv.Status.Should().Be(InvoiceStatus.Paid);
        paidInv.PaidAmount.Should().Be(1890.00m);
        paidInv.BalanceDue.Should().Be(0.00m);

        // 4. REFUND GOVERNANCE & BALANCED DOUBLE-ENTRY ACCOUNTING + TRIAL BALANCE
        (await cashierClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/refunds", new CreateRefundRequest
        {
            Amount = 150.00m, Reason = "Cashier blocked from approving refunds"
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await finMgrClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/refunds", new CreateRefundRequest
        {
            Amount = 2500.00m, Reason = "Exceeds paid amount check"
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await finMgrClient.PostAsJsonAsync($"/api/v1/billing/invoices/{invoice.Id}/refunds", new CreateRefundRequest
        {
            Amount = 150.00m,
            PaymentMethod = PaymentMethod.BankTransfer,
            Reason = "Overcharged surgical consumable adjustment"
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        var accountsList = (await (await acctClient.GetAsync($"/api/v1/accounts/chart?hospitalId={h1.Id}"))
            .Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<AccountDto>>>())!.Data!;
        var cashAcct = accountsList.Single(a => a.Code == "1000");
        var expAcct = accountsList.Single(a => a.Code == "5000");

        // Unbalanced manual journal must fail validation (400 BadRequest)
        (await acctClient.PostAsJsonAsync("/api/v1/accounts/journals", new CreateJournalEntryRequest
        {
            HospitalId = h1.Id,
            Description = "Out of balance",
            Lines =
            [
                new JournalLineInput { AccountId = expAcct.Id, DebitAmount = 250m },
                new JournalLineInput { AccountId = cashAcct.Id, CreditAmount = 200m }
            ]
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Balanced manual journal succeeds (201)
        (await acctClient.PostAsJsonAsync("/api/v1/accounts/journals", new CreateJournalEntryRequest
        {
            HospitalId = h1.Id,
            Description = "Cash allowance settlement",
            Lines =
            [
                new JournalLineInput { AccountId = expAcct.Id, DebitAmount = 250m },
                new JournalLineInput { AccountId = cashAcct.Id, CreditAmount = 250m }
            ]
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        var tbResp = await acctClient.GetAsync($"/api/v1/accounts/reports/trial-balance?hospitalId={h1.Id}");
        tbResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var tb = (await tbResp.Content.ReadFromJsonAsync<ApiResponse<TrialBalanceReportDto>>())!.Data!;
        tb.IsBalanced.Should().BeTrue();
        tb.GrandTotalDebit.Should().Be(tb.GrandTotalCredit);
        tb.GrandTotalDebit.Should().BeGreaterThan(0m);

        var fsResp = await acctClient.GetAsync($"/api/v1/accounts/reports/financial-statements?hospitalId={h1.Id}");
        fsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var fs = (await fsResp.Content.ReadFromJsonAsync<ApiResponse<FinancialStatementsDto>>())!.Data!;
        fs.TotalRevenue.Should().Be(1800.00m);
        fs.TotalExpense.Should().Be(400.00m); // 150 refund + 250 manual expense
        fs.NetIncome.Should().Be(1400.00m);
        fs.TotalBilledAmount.Should().Be(1890.00m);
        fs.TotalCollectedAmount.Should().Be(1890.00m);
        fs.TotalRefundedAmount.Should().Be(150.00m);
        fs.TotalOutstandingReceivables.Should().Be(0.00m);

        // 5. CROSS-HOSPITAL ISOLATION & AUDIT LOGS
        (await admin2Client.GetAsync($"/api/v1/billing/invoices/{invoice.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/insurance/claims/{claim.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/accounts/reports/trial-balance?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        (await db.AuditLogs.AnyAsync(a => a.Action == "INVOICE_DISCOUNT_APPROVED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "INVOICE_APPROVED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PAYMENT_RECORDED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PATIENT_REFUND_APPROVED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "INSURANCE_CLAIM_SETTLED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "JOURNAL_ENTRY_POSTED")).Should().BeTrue();
    }

    private async Task<HttpClient> CreateAuthedClientAsync(string loginRoute, string username, string password)
    {
        var client = _factory.CreateClient();
        var auth = await LoginAsync(client, loginRoute, username, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static async Task<HospitalDto> CreateHospitalAsync(HttpClient superClient, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            name, code, $"REG-{code}", $"LIC-{code}", "Super-Specialty",
            "800 Finance Blvd", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000081", $"info@{code.ToLowerInvariant()}.hms.local"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient superClient, Guid hospitalId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            hospitalId, name, code, "800 Finance Blvd", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000082", $"branch@{code.ToLowerInvariant()}.hms.local", true));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<BranchDto>>())!.Data!;
    }

    private static async Task<PatientDto> CreatePatientAsync(
        HttpClient client, Guid hospitalId, Guid branchId, string fullName, string contact)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/patients", new CreatePatientRequest(
            hospitalId, branchId, fullName, new DateOnly(1988, 9, 12), null, "Female", "O+",
            contact, $"{fullName.Replace(" ", ".").ToLowerInvariant()}@p8example.com", "General", "Walk-In",
            null, true, "20 Nariman Point", null, "Mumbai", "Maharashtra", "400021", "India",
            "Kin", "Spouse", "9899000081"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!.Patient;
    }

    private static async Task<UserDetailDto> CreateUserAsync(
        HttpClient superClient, string userName, string email, string fullName,
        UserPortalType portalType, List<Guid> roleIds, Guid hospitalId, Guid? branchId)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            userName, email, fullName, "StrongPass@2026!", portalType,
            MustChangePassword: false,
            RoleIds: roleIds,
            Hospitals: [new HospitalScopeInput(hospitalId, null, null, true)],
            Branches: branchId.HasValue ? [new BranchScopeInput(hospitalId, branchId.Value, null, null, true)] : null,
            Departments: null));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<UserDetailDto>>())!.Data!;
    }

    private static async Task<AuthTokenResponse> LoginAsync(HttpClient client, string route, string identifier, string password)
    {
        var resp = await client.PostAsJsonAsync(route, new LoginRequest(identifier, password));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<AuthTokenResponse>>())!.Data!;
    }

    private async Task<Guid> GetRoleIdAsync(string roleName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        return (await db.Roles.FirstAsync(r => r.NormalizedName == roleName.ToUpperInvariant())).Id;
    }
}
