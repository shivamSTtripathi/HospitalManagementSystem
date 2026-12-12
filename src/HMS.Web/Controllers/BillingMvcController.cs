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
public sealed class BillingController : Controller
{
    private readonly IBillingService _billingService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreateTaxConfigurationRequest> _taxValidator;
    private readonly IValidator<CreateBillingPackageRequest> _packageValidator;
    private readonly IValidator<CreateInvoiceRequest> _invoiceValidator;
    private readonly IValidator<ApplyInvoiceDiscountRequest> _discountValidator;
    private readonly IValidator<CancelInvoiceRequest> _cancelValidator;
    private readonly IValidator<ReceivePatientDepositRequest> _depositValidator;
    private readonly IValidator<RecordPaymentRequest> _paymentValidator;
    private readonly IValidator<CreateRefundRequest> _refundValidator;

    public BillingController(
        IBillingService billingService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IPatientService patientService,
        IValidator<CreateTaxConfigurationRequest> taxValidator,
        IValidator<CreateBillingPackageRequest> packageValidator,
        IValidator<CreateInvoiceRequest> invoiceValidator,
        IValidator<ApplyInvoiceDiscountRequest> discountValidator,
        IValidator<CancelInvoiceRequest> cancelValidator,
        IValidator<ReceivePatientDepositRequest> depositValidator,
        IValidator<RecordPaymentRequest> paymentValidator,
        IValidator<CreateRefundRequest> refundValidator)
    {
        _billingService = billingService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _patientService = patientService;
        _taxValidator = taxValidator;
        _packageValidator = packageValidator;
        _invoiceValidator = invoiceValidator;
        _discountValidator = discountValidator;
        _cancelValidator = cancelValidator;
        _depositValidator = depositValidator;
        _paymentValidator = paymentValidator;
        _refundValidator = refundValidator;
    }

    [HttpGet]
    [HasPermission("Billing.Invoice.View")]
    public async Task<IActionResult> Index([FromQuery] InvoiceListQuery query, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = query.HospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = query.BranchId ?? branches.FirstOrDefault()?.Id;

        var invoices = await _billingService.GetInvoicesAsync(query, cancellationToken);
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var taxes = await _billingService.GetTaxesAsync(selectedHospitalId, cancellationToken);
        var packages = await _billingService.GetPackagesAsync(selectedHospitalId, cancellationToken);
        var deposits = await _billingService.GetPatientDepositsAsync(selectedHospitalId, null, cancellationToken);

        return View(new BillingIndexViewModel
        {
            Query = query,
            Invoices = invoices,
            Hospitals = hospitals,
            Branches = branches,
            Patients = patients,
            Taxes = taxes,
            Packages = packages,
            Deposits = deposits,
            CreateInvoice = new CreateInvoiceRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty
            },
            ReceiveDeposit = new ReceivePatientDepositRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty
            }
        });
    }

    [HttpGet]
    [HasPermission("Billing.Invoice.View")]
    public async Task<IActionResult> Configuration(Guid? hospitalId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        return View(new BillingConfigViewModel
        {
            HospitalId = selectedHospitalId,
            Hospitals = hospitals,
            Taxes = await _billingService.GetTaxesAsync(selectedHospitalId, cancellationToken),
            Packages = await _billingService.GetPackagesAsync(selectedHospitalId, cancellationToken),
            CreateTax = new CreateTaxConfigurationRequest { HospitalId = selectedHospitalId ?? Guid.Empty },
            CreatePackage = new CreateBillingPackageRequest { HospitalId = selectedHospitalId ?? Guid.Empty }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Tax.Manage")]
    public async Task<IActionResult> CreateTax(CreateTaxConfigurationRequest request, CancellationToken cancellationToken)
    {
        var val = await _taxValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Configuration), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _billingService.CreateTaxAsync(request, cancellationToken);
            TempData["Success"] = $"Tax configuration {created.Code} ({created.RatePercentage}%) saved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Configuration), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Tax.Manage")]
    public async Task<IActionResult> CreatePackage(CreateBillingPackageRequest request, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => !string.IsNullOrWhiteSpace(i.ServiceCode)).ToList();
        var val = await _packageValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Configuration), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _billingService.CreatePackageAsync(request, cancellationToken);
            TempData["Success"] = $"Billing package {created.Code} ({created.Name}) saved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Configuration), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Invoice.Create")]
    public async Task<IActionResult> CreateInvoice(CreateInvoiceRequest request, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => !string.IsNullOrWhiteSpace(i.ServiceCode) && i.Quantity > 0).ToList();
        var val = await _invoiceValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _billingService.CreateInvoiceAsync(request, cancellationToken);
            TempData["Success"] = $"Invoice {created.InvoiceNumber} drafted.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Payment.Create")]
    public async Task<IActionResult> ReceiveDeposit(ReceivePatientDepositRequest request, CancellationToken cancellationToken)
    {
        var val = await _depositValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var dep = await _billingService.ReceiveDepositAsync(request, cancellationToken);
            TempData["Success"] = $"Deposit {dep.DepositNumber} ({dep.InitialAmount:N2}) received.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpGet]
    [HasPermission("Billing.Invoice.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await _billingService.GetInvoiceByIdAsync(id, cancellationToken);
        var deposits = (await _billingService.GetPatientDepositsAsync(invoice.HospitalId, invoice.PatientId, cancellationToken))
            .Where(d => d.RemainingBalance > 0m)
            .ToList();

        return View(new BillingInvoiceDetailsViewModel
        {
            Invoice = invoice,
            AvailableDeposits = deposits
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Discount.Approve")]
    public async Task<IActionResult> ApplyDiscount(Guid id, ApplyInvoiceDiscountRequest request, CancellationToken cancellationToken)
    {
        var val = await _discountValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _billingService.ApplyDiscountAsync(id, request, cancellationToken);
            TempData["Success"] = "Invoice discount approved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Invoice.Approve")]
    public async Task<IActionResult> ApproveInvoice(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _billingService.ApproveInvoiceAsync(id, cancellationToken);
            TempData["Success"] = "Invoice approved and posted to general ledger.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Invoice.Cancel")]
    public async Task<IActionResult> CancelInvoice(Guid id, CancelInvoiceRequest request, CancellationToken cancellationToken)
    {
        var val = await _cancelValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _billingService.CancelInvoiceAsync(id, request, cancellationToken);
            TempData["Success"] = "Invoice cancelled.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Payment.Create")]
    public async Task<IActionResult> RecordPayment(Guid id, RecordPaymentRequest request, CancellationToken cancellationToken)
    {
        var val = await _paymentValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _billingService.RecordPaymentAsync(id, request, cancellationToken);
            TempData["Success"] = $"Payment of {request.Amount:N2} recorded.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Billing.Refund.Approve")]
    public async Task<IActionResult> ProcessRefund(Guid id, CreateRefundRequest request, CancellationToken cancellationToken)
    {
        var val = await _refundValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var rfd = await _billingService.ProcessRefundAsync(id, request, cancellationToken);
            TempData["Success"] = $"Refund {rfd.ReceiptNumber} ({rfd.Amount:N2}) processed.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
