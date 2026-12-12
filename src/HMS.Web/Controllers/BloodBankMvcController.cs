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
public sealed class BloodBankController : Controller
{
    private readonly IBloodBankService _bloodBankService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreateBloodDonorRequest> _donorValidator;
    private readonly IValidator<CollectBloodBagRequest> _bagValidator;
    private readonly IValidator<IssueBloodBagRequest> _issueValidator;

    public BloodBankController(
        IBloodBankService bloodBankService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IPatientService patientService,
        IValidator<CreateBloodDonorRequest> donorValidator,
        IValidator<CollectBloodBagRequest> bagValidator,
        IValidator<IssueBloodBagRequest> issueValidator)
    {
        _bloodBankService = bloodBankService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _patientService = patientService;
        _donorValidator = donorValidator;
        _bagValidator = bagValidator;
        _issueValidator = issueValidator;
    }

    [HttpGet]
    [HasPermission("BloodBank.Inventory.View")]
    public async Task<IActionResult> Index(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;

        return View(new BloodBankIndexViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items,
            Donors = await _bloodBankService.GetDonorsAsync(selectedHospitalId, cancellationToken),
            Bags = await _bloodBankService.GetBagsAsync(selectedHospitalId, selectedBranchId, cancellationToken),
            Transfusions = await _bloodBankService.GetTransfusionsAsync(selectedHospitalId, cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("BloodBank.Donor.Manage")]
    public async Task<IActionResult> RegisterDonor(CreateBloodDonorRequest request, Guid? branchId, CancellationToken cancellationToken)
    {
        var val = await _donorValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId });
        }

        try
        {
            var created = await _bloodBankService.RegisterDonorAsync(request, cancellationToken);
            TempData["Success"] = $"Donor {created.DonorNumber} ({created.FullName}) registered.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("BloodBank.Donor.Manage")]
    public async Task<IActionResult> CollectBag(CollectBloodBagRequest request, CancellationToken cancellationToken)
    {
        var val = await _bagValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var bag = await _bloodBankService.CollectBagAsync(request, cancellationToken);
            TempData["Success"] = $"Blood bag {bag.BagNumber} collected into Quarantine.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("BloodBank.Donor.Manage")]
    public async Task<IActionResult> ScreenBag(Guid id, ScreenBloodBagRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _bloodBankService.ScreenBagAsync(id, request, cancellationToken);
            TempData["Success"] = $"Bag {updated.BagNumber} screened: {updated.ScreeningStatus} ({updated.Status}).";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("BloodBank.Bag.Issue")]
    public async Task<IActionResult> IssueBag(IssueBloodBagRequest request, CancellationToken cancellationToken)
    {
        var val = await _issueValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var issued = await _bloodBankService.IssueBagAsync(request, cancellationToken);
            TempData["Success"] = $"Blood bag {issued.BagNumber} issued ({issued.IssueNumber}).";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }
}
