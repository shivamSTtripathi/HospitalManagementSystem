using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

[ApiVersion("1.0")]
[Authorize]
public sealed class BillingController : BaseApiController
{
    private readonly IBillingService _billingService;
    private readonly IValidator<CreateTaxConfigurationRequest> _taxValidator;
    private readonly IValidator<CreateBillingPackageRequest> _packageValidator;
    private readonly IValidator<CreateInvoiceRequest> _invoiceValidator;
    private readonly IValidator<GenerateEncounterInvoiceRequest> _encounterValidator;
    private readonly IValidator<ApplyInvoiceDiscountRequest> _discountValidator;
    private readonly IValidator<CancelInvoiceRequest> _cancelValidator;
    private readonly IValidator<ReceivePatientDepositRequest> _depositValidator;
    private readonly IValidator<RecordPaymentRequest> _paymentValidator;
    private readonly IValidator<CreateRefundRequest> _refundValidator;

    public BillingController(
        IBillingService billingService,
        IValidator<CreateTaxConfigurationRequest> taxValidator,
        IValidator<CreateBillingPackageRequest> packageValidator,
        IValidator<CreateInvoiceRequest> invoiceValidator,
        IValidator<GenerateEncounterInvoiceRequest> encounterValidator,
        IValidator<ApplyInvoiceDiscountRequest> discountValidator,
        IValidator<CancelInvoiceRequest> cancelValidator,
        IValidator<ReceivePatientDepositRequest> depositValidator,
        IValidator<RecordPaymentRequest> paymentValidator,
        IValidator<CreateRefundRequest> refundValidator)
    {
        _billingService = billingService;
        _taxValidator = taxValidator;
        _packageValidator = packageValidator;
        _invoiceValidator = invoiceValidator;
        _encounterValidator = encounterValidator;
        _discountValidator = discountValidator;
        _cancelValidator = cancelValidator;
        _depositValidator = depositValidator;
        _paymentValidator = paymentValidator;
        _refundValidator = refundValidator;
    }

    [HttpGet("taxes")]
    [HasPermission("Billing.Invoice.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TaxConfigurationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TaxConfigurationDto>>>> GetTaxes(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _billingService.GetTaxesAsync(hospitalId, cancellationToken), "Tax configurations retrieved.");
    }

    [HttpPost("taxes")]
    [HasPermission("Billing.Tax.Manage")]
    [ProducesResponseType(typeof(ApiResponse<TaxConfigurationDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<TaxConfigurationDto>>> CreateTax(
        [FromBody] CreateTaxConfigurationRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_taxValidator, request, cancellationToken);
        var created = await _billingService.CreateTaxAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetTaxes), new { hospitalId = created.HospitalId }, created, "Tax configuration created.");
    }

    [HttpGet("packages")]
    [HasPermission("Billing.Invoice.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BillingPackageDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BillingPackageDto>>>> GetPackages(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _billingService.GetPackagesAsync(hospitalId, cancellationToken), "Billing packages retrieved.");
    }

    [HttpPost("packages")]
    [HasPermission("Billing.Tax.Manage")]
    [ProducesResponseType(typeof(ApiResponse<BillingPackageDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<BillingPackageDto>>> CreatePackage(
        [FromBody] CreateBillingPackageRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_packageValidator, request, cancellationToken);
        var created = await _billingService.CreatePackageAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetPackages), new { hospitalId = created.HospitalId }, created, "Billing package created.");
    }

    [HttpGet("invoices")]
    [HasPermission("Billing.Invoice.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<InvoiceDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<InvoiceDto>>>> GetInvoices(
        [FromQuery] InvoiceListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _billingService.GetInvoicesAsync(query, cancellationToken), "Invoices retrieved.");
    }

    [HttpGet("invoices/{id:guid}")]
    [HasPermission("Billing.Invoice.View")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> GetInvoiceById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _billingService.GetInvoiceByIdAsync(id, cancellationToken), "Invoice retrieved.");
    }

    [HttpPost("invoices")]
    [HasPermission("Billing.Invoice.Create")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> CreateInvoice(
        [FromBody] CreateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_invoiceValidator, request, cancellationToken);
        var created = await _billingService.CreateInvoiceAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetInvoiceById), new { id = created.Id }, created, "Invoice drafted.");
    }

    [HttpPost("invoices/from-encounter")]
    [HasPermission("Billing.Invoice.Create")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> GenerateFromEncounter(
        [FromBody] GenerateEncounterInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_encounterValidator, request, cancellationToken);
        var created = await _billingService.GenerateEncounterInvoiceAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetInvoiceById), new { id = created.Id }, created, "Encounter invoice generated.");
    }

    [HttpPost("invoices/{id:guid}/discount")]
    [HasPermission("Billing.Discount.Approve")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> ApplyDiscount(
        Guid id,
        [FromBody] ApplyInvoiceDiscountRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_discountValidator, request, cancellationToken);
        return SuccessResponse(await _billingService.ApplyDiscountAsync(id, request, cancellationToken), "Discount approved and applied.");
    }

    [HttpPost("invoices/{id:guid}/approve")]
    [HasPermission("Billing.Invoice.Approve")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> ApproveInvoice(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _billingService.ApproveInvoiceAsync(id, cancellationToken), "Invoice approved and posted to general ledger.");
    }

    [HttpPost("invoices/{id:guid}/cancel")]
    [HasPermission("Billing.Invoice.Cancel")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> CancelInvoice(
        Guid id,
        [FromBody] CancelInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_cancelValidator, request, cancellationToken);
        return SuccessResponse(await _billingService.CancelInvoiceAsync(id, request, cancellationToken), "Invoice cancelled.");
    }

    [HttpGet("deposits")]
    [HasPermission("Billing.Invoice.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PatientDepositDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PatientDepositDto>>>> GetDeposits(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? patientId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _billingService.GetPatientDepositsAsync(hospitalId, patientId, cancellationToken), "Patient deposits retrieved.");
    }

    [HttpPost("deposits")]
    [HasPermission("Billing.Payment.Create")]
    [ProducesResponseType(typeof(ApiResponse<PatientDepositDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PatientDepositDto>>> ReceiveDeposit(
        [FromBody] ReceivePatientDepositRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_depositValidator, request, cancellationToken);
        var created = await _billingService.ReceiveDepositAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetDeposits), new { hospitalId = created.HospitalId, patientId = created.PatientId }, created, "Patient advance deposit recorded.");
    }

    [HttpPost("invoices/{id:guid}/payments")]
    [HasPermission("Billing.Payment.Create")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> RecordPayment(
        Guid id,
        [FromBody] RecordPaymentRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_paymentValidator, request, cancellationToken);
        return SuccessResponse(await _billingService.RecordPaymentAsync(id, request, cancellationToken), "Payment recorded.");
    }

    [HttpPost("invoices/{id:guid}/refunds")]
    [HasPermission("Billing.Refund.Approve")]
    [ProducesResponseType(typeof(ApiResponse<PaymentTransactionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PaymentTransactionDto>>> ProcessRefund(
        Guid id,
        [FromBody] CreateRefundRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_refundValidator, request, cancellationToken);
        var refunded = await _billingService.ProcessRefundAsync(id, request, cancellationToken);
        return CreatedResponse(nameof(GetInvoiceById), new { id }, refunded, "Patient refund approved and posted.");
    }
}
