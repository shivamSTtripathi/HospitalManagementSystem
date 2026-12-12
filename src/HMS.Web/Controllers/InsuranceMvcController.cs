using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class InsuranceController : Controller
{
    private readonly IInsuranceService _insuranceService;
    private readonly IBillingService _billingService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreateInsuranceProviderRequest> _providerValidator;
    private readonly IValidator<CreatePatientInsurancePolicyRequest> _policyValidator;
    private readonly IValidator<CreateInsuranceClaimRequest> _claimValidator;

    public InsuranceController(
        IInsuranceService insuranceService,
        IBillingService billingService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IPatientService patientService,
        IValidator<CreateInsuranceProviderRequest> providerValidator,
        IValidator<CreatePatientInsurancePolicyRequest> policyValidator,
        IValidator<CreateInsuranceClaimRequest> claimValidator)
    {
        _insuranceService = insuranceService;
        _billingService = billingService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _patientService = patientService;
        _providerValidator = providerValidator;
        _policyValidator = policyValidator;
        _claimValidator = claimValidator;
    }

    [HttpGet]
    [HasPermission("Insurance.Claim.View")]
    public async Task<IActionResult> Index([FromQuery] InsuranceClaimListQuery query, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = query.HospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = query.BranchId ?? branches.FirstOrDefault()?.Id;

        var claims = await _insuranceService.GetClaimsAsync(query, cancellationToken);
        var providers = await _insuranceService.GetProvidersAsync(selectedHospitalId, cancellationToken);
        var policies = await _insuranceService.GetPatientPoliciesAsync(selectedHospitalId, null, cancellationToken);
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var invoices = (await _billingService.GetInvoicesAsync(new InvoiceListQuery { HospitalId = selectedHospitalId, PageSize = 100 }, cancellationToken))
            .Items.Where(i => i.BalanceDue > 0m).ToList();

        return View(new InsuranceIndexViewModel
        {
            Query = query,
            Claims = claims,
            Hospitals = hospitals,
            Branches = branches,
            Patients = patients,
            Providers = providers,
            Policies = policies,
            OpenInvoices = invoices,
            CreateProvider = new CreateInsuranceProviderRequest { HospitalId = selectedHospitalId ?? Guid.Empty },
            CreatePolicy = new CreatePatientInsurancePolicyRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                ValidFrom = DateOnly.FromDateTime(DateTime.UtcNow),
                ValidTo = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1))
            },
            CreateClaim = new CreateInsuranceClaimRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Provider.Manage")]
    public async Task<IActionResult> CreateProvider(CreateInsuranceProviderRequest request, CancellationToken cancellationToken)
    {
        var val = await _providerValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _insuranceService.CreateProviderAsync(request, cancellationToken);
            TempData["Success"] = $"Insurance provider {created.Code} ({created.Name}) saved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Provider.Manage")]
    public async Task<IActionResult> CreatePolicy(CreatePatientInsurancePolicyRequest request, CancellationToken cancellationToken)
    {
        var val = await _policyValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _insuranceService.CreatePatientPolicyAsync(request, cancellationToken);
            TempData["Success"] = $"Policy {created.PolicyNumber} enrolled.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Provider.Manage")]
    public async Task<IActionResult> VerifyPolicy(Guid policyId, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            var verified = await _insuranceService.VerifyPatientPolicyAsync(policyId, cancellationToken);
            TempData["Success"] = $"Policy {verified.PolicyNumber} verified.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Claim.Create")]
    public async Task<IActionResult> CreateClaim(CreateInsuranceClaimRequest request, CancellationToken cancellationToken)
    {
        var val = await _claimValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _insuranceService.CreateClaimOrPreAuthAsync(request, cancellationToken);
            TempData["Success"] = $"Claim {created.ClaimNumber} ({created.Status}) created.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Claim.Approve")]
    public async Task<IActionResult> ApprovePreAuth(Guid id, ApprovePreAuthRequest request, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _insuranceService.ApprovePreAuthAsync(id, request, cancellationToken);
            TempData["Success"] = $"Pre-Auth approved ({updated.PreAuthCode}).";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Claim.Create")]
    public async Task<IActionResult> SubmitClaim(Guid id, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _insuranceService.SubmitClaimAsync(id, cancellationToken);
            TempData["Success"] = $"Claim {updated.ClaimNumber} submitted.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Claim.Approve")]
    public async Task<IActionResult> ApproveClaim(Guid id, ApproveInsuranceClaimRequest request, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _insuranceService.ApproveClaimAsync(id, request, cancellationToken);
            TempData["Success"] = $"Claim {updated.ClaimNumber} approved ({updated.ApprovedAmount:N2}).";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Claim.Reject")]
    public async Task<IActionResult> RejectClaim(Guid id, RejectInsuranceClaimRequest request, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _insuranceService.RejectClaimAsync(id, request, cancellationToken);
            TempData["Success"] = $"Claim {updated.ClaimNumber} rejected.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Insurance.Claim.Approve")]
    public async Task<IActionResult> SettleClaim(Guid id, SettleInsuranceClaimRequest request, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            var settled = await _insuranceService.SettleClaimAsync(id, request, cancellationToken);
            TempData["Success"] = $"Claim {settled.ClaimNumber} settled ({settled.SettledAmount:N2}).";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }
}
