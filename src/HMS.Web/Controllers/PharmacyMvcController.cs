using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class PharmacyController : Controller
{
    private readonly IPharmacyService _pharmacyService;
    private readonly IInventoryService _inventoryService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IPatientService _patientService;
    private readonly IPrescriptionService _prescriptionService;
    private readonly IValidator<CreateMedicineRequest> _medicineValidator;
    private readonly IValidator<ReceiveMedicineBatchRequest> _batchValidator;
    private readonly IValidator<DispensePrescriptionRequest> _dispenseValidator;
    private readonly IValidator<CreateOtcSaleRequest> _otcValidator;
    private readonly IValidator<CreatePharmacyReturnRequest> _returnValidator;

    public PharmacyController(
        IPharmacyService pharmacyService,
        IInventoryService inventoryService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IPatientService patientService,
        IPrescriptionService prescriptionService,
        IValidator<CreateMedicineRequest> medicineValidator,
        IValidator<ReceiveMedicineBatchRequest> batchValidator,
        IValidator<DispensePrescriptionRequest> dispenseValidator,
        IValidator<CreateOtcSaleRequest> otcValidator,
        IValidator<CreatePharmacyReturnRequest> returnValidator)
    {
        _pharmacyService = pharmacyService;
        _inventoryService = inventoryService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _patientService = patientService;
        _prescriptionService = prescriptionService;
        _medicineValidator = medicineValidator;
        _batchValidator = batchValidator;
        _dispenseValidator = dispenseValidator;
        _otcValidator = otcValidator;
        _returnValidator = returnValidator;
    }

    [HttpGet]
    [HasPermission("Pharmacy.Medicine.View")]
    public async Task<IActionResult> Index([FromQuery] PharmacyListQuery query, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = query.HospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = query.BranchId ?? branches.FirstOrDefault()?.Id;

        var sales = await _pharmacyService.GetSalesAsync(query, cancellationToken);
        var alerts = await _pharmacyService.GetAlertsAsync(selectedHospitalId, 30, cancellationToken);
        var medicines = await _pharmacyService.GetMedicinesAsync(selectedHospitalId, null, cancellationToken);
        var batches = await _pharmacyService.GetBatchesAsync(selectedHospitalId, selectedBranchId, null, includeExpired: false, cancellationToken);
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;

        var approvedRx = (await _prescriptionService.GetPrescriptionsAsync(new PrescriptionListQuery
        {
            HospitalId = selectedHospitalId,
            Status = PrescriptionStatus.Approved,
            PageSize = 50
        }, cancellationToken)).Items;
        var partialRx = (await _prescriptionService.GetPrescriptionsAsync(new PrescriptionListQuery
        {
            HospitalId = selectedHospitalId,
            Status = PrescriptionStatus.PartiallyDispensed,
            PageSize = 50
        }, cancellationToken)).Items;

        return View(new PharmacyIndexViewModel
        {
            Query = query,
            Sales = sales,
            Alerts = alerts,
            Hospitals = hospitals,
            Branches = branches,
            Medicines = medicines,
            Batches = batches,
            Patients = patients,
            ApprovedPrescriptions = approvedRx.Concat(partialRx).OrderByDescending(x => x.PrescribedAtUtc).ToList(),
            CreateOtcSale = new CreateOtcSaleRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty,
                Strategy = StockAllocationStrategy.FEFO
            },
            ReceiveBatch = new ReceiveMedicineBatchRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty,
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(12))
            }
        });
    }

    [HttpGet]
    [HasPermission("Pharmacy.Medicine.View")]
    public async Task<IActionResult> Catalog(Guid? hospitalId, string? search, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var suppliers = await _inventoryService.GetSuppliersAsync(selectedHospitalId, cancellationToken);
        var medicines = await _pharmacyService.GetMedicinesAsync(selectedHospitalId, search, cancellationToken);
        var batches = await _pharmacyService.GetBatchesAsync(selectedHospitalId, null, null, includeExpired: true, cancellationToken);

        return View(new PharmacyCatalogViewModel
        {
            HospitalId = selectedHospitalId,
            Search = search,
            Hospitals = hospitals,
            Branches = branches,
            Suppliers = suppliers,
            Medicines = medicines,
            Batches = batches,
            CreateMedicine = new CreateMedicineRequest { HospitalId = selectedHospitalId ?? Guid.Empty },
            ReceiveBatch = new ReceiveMedicineBatchRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(12))
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Pharmacy.Medicine.Create")]
    public async Task<IActionResult> CreateMedicine(CreateMedicineRequest request, CancellationToken cancellationToken)
    {
        var val = await _medicineValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Catalog), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _pharmacyService.CreateMedicineAsync(request, cancellationToken);
            TempData["Success"] = $"Medicine {created.Code} ({created.Name}) added.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Catalog), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Pharmacy.Stock.Manage")]
    public async Task<IActionResult> ReceiveBatch(ReceiveMedicineBatchRequest request, string? returnAction, CancellationToken cancellationToken)
    {
        var val = await _batchValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(returnAction == nameof(Catalog) ? nameof(Catalog) : nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var batch = await _pharmacyService.ReceiveBatchAsync(request, cancellationToken);
            TempData["Success"] = $"Batch {batch.BatchNumber} ({batch.InitialQuantity} units) received.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(returnAction == nameof(Catalog) ? nameof(Catalog) : nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpGet]
    [HasPermission("Pharmacy.Prescription.Dispense")]
    public async Task<IActionResult> Dispense(Guid prescriptionId, CancellationToken cancellationToken)
    {
        var rx = await _prescriptionService.GetPrescriptionByIdAsync(prescriptionId, cancellationToken);
        var medicines = await _pharmacyService.GetMedicinesAsync(rx.HospitalId, null, cancellationToken);
        return View(new PharmacyDispenseViewModel
        {
            Prescription = rx,
            Medicines = medicines
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Pharmacy.Prescription.Dispense")]
    public async Task<IActionResult> Dispense(Guid prescriptionId, DispensePrescriptionRequest request, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => i.MedicineId != Guid.Empty && i.Quantity > 0).ToList();
        var val = await _dispenseValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Dispense), new { prescriptionId });
        }

        try
        {
            var sale = await _pharmacyService.DispensePrescriptionAsync(prescriptionId, request, cancellationToken);
            TempData["Success"] = $"Dispensed {sale.SaleNumber} using {sale.AllocationStrategy} (Net: {sale.NetAmount:N2}).";
            return RedirectToAction(nameof(Index), new { hospitalId = sale.HospitalId });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Dispense), new { prescriptionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Pharmacy.Sale.Create")]
    public async Task<IActionResult> CreateOtcSale(CreateOtcSaleRequest request, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => i.MedicineId != Guid.Empty && i.Quantity > 0).ToList();
        var val = await _otcValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var sale = await _pharmacyService.CreateOtcSaleAsync(request, cancellationToken);
            TempData["Success"] = $"OTC Sale {sale.SaleNumber} completed (Net: {sale.NetAmount:N2}).";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Pharmacy.Return.Process")]
    public async Task<IActionResult> ProcessReturn(Guid pharmacySaleId, CreatePharmacyReturnRequest request, Guid? hospitalId, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => i.PharmacySaleItemId != Guid.Empty && i.QuantityToReturn > 0).ToList();
        var val = await _returnValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId });
        }

        try
        {
            var ret = await _pharmacyService.ProcessReturnAsync(pharmacySaleId, request, cancellationToken);
            TempData["Success"] = $"Return {ret.ReturnNumber} processed (Refund: {ret.TotalRefundAmount:N2}).";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }
}
