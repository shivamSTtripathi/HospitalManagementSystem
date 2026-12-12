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
public sealed class PharmacyController : BaseApiController
{
    private readonly IPharmacyService _pharmacyService;
    private readonly IValidator<CreateMedicineRequest> _medicineValidator;
    private readonly IValidator<ReceiveMedicineBatchRequest> _batchValidator;
    private readonly IValidator<DispensePrescriptionRequest> _dispenseValidator;
    private readonly IValidator<CreateOtcSaleRequest> _otcValidator;
    private readonly IValidator<CreatePharmacyReturnRequest> _returnValidator;

    public PharmacyController(
        IPharmacyService pharmacyService,
        IValidator<CreateMedicineRequest> medicineValidator,
        IValidator<ReceiveMedicineBatchRequest> batchValidator,
        IValidator<DispensePrescriptionRequest> dispenseValidator,
        IValidator<CreateOtcSaleRequest> otcValidator,
        IValidator<CreatePharmacyReturnRequest> returnValidator)
    {
        _pharmacyService = pharmacyService;
        _medicineValidator = medicineValidator;
        _batchValidator = batchValidator;
        _dispenseValidator = dispenseValidator;
        _otcValidator = otcValidator;
        _returnValidator = returnValidator;
    }

    [HttpGet("medicines")]
    [HasPermission("Pharmacy.Medicine.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MedicineDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MedicineDto>>>> GetMedicines(
        [FromQuery] Guid? hospitalId,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _pharmacyService.GetMedicinesAsync(hospitalId, search, cancellationToken), "Medicines retrieved.");
    }

    [HttpPost("medicines")]
    [HasPermission("Pharmacy.Medicine.Create")]
    [ProducesResponseType(typeof(ApiResponse<MedicineDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<MedicineDto>>> CreateMedicine(
        [FromBody] CreateMedicineRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_medicineValidator, request, cancellationToken);
        var created = await _pharmacyService.CreateMedicineAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetMedicines), new { hospitalId = created.HospitalId }, created, "Medicine added to catalog.");
    }

    [HttpGet("batches")]
    [HasPermission("Pharmacy.Medicine.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MedicineBatchDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MedicineBatchDto>>>> GetBatches(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? medicineId,
        [FromQuery] bool includeExpired = false,
        CancellationToken cancellationToken = default)
    {
        return SuccessResponse(await _pharmacyService.GetBatchesAsync(hospitalId, branchId, medicineId, includeExpired, cancellationToken), "Medicine batches retrieved.");
    }

    [HttpPost("batches")]
    [HasPermission("Pharmacy.Stock.Manage")]
    [ProducesResponseType(typeof(ApiResponse<MedicineBatchDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<MedicineBatchDto>>> ReceiveBatch(
        [FromBody] ReceiveMedicineBatchRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_batchValidator, request, cancellationToken);
        var created = await _pharmacyService.ReceiveBatchAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetBatches), new { hospitalId = created.HospitalId, branchId = created.BranchId, medicineId = created.MedicineId }, created, "Medicine batch received.");
    }

    [HttpGet("sales")]
    [HasPermission("Pharmacy.Medicine.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PharmacySaleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<PharmacySaleDto>>>> GetSales(
        [FromQuery] PharmacyListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _pharmacyService.GetSalesAsync(query, cancellationToken), "Pharmacy sales retrieved.");
    }

    [HttpGet("sales/{id:guid}")]
    [HasPermission("Pharmacy.Medicine.View")]
    [ProducesResponseType(typeof(ApiResponse<PharmacySaleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PharmacySaleDto>>> GetSale(
        Guid id,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _pharmacyService.GetSaleByIdAsync(id, cancellationToken), "Pharmacy sale retrieved.");
    }

    [HttpPost("prescriptions/{prescriptionId:guid}/dispense")]
    [HasPermission("Pharmacy.Prescription.Dispense")]
    [ProducesResponseType(typeof(ApiResponse<PharmacySaleDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PharmacySaleDto>>> DispensePrescription(
        Guid prescriptionId,
        [FromBody] DispensePrescriptionRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_dispenseValidator, request, cancellationToken);
        var sale = await _pharmacyService.DispensePrescriptionAsync(prescriptionId, request, cancellationToken);
        return CreatedResponse(nameof(GetSale), new { id = sale.Id }, sale, "Prescription dispensed successfully.");
    }

    [HttpPost("otc-sales")]
    [HasPermission("Pharmacy.Sale.Create")]
    [ProducesResponseType(typeof(ApiResponse<PharmacySaleDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PharmacySaleDto>>> CreateOtcSale(
        [FromBody] CreateOtcSaleRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_otcValidator, request, cancellationToken);
        var sale = await _pharmacyService.CreateOtcSaleAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetSale), new { id = sale.Id }, sale, "OTC sale completed.");
    }

    [HttpPost("sales/{saleId:guid}/returns")]
    [HasPermission("Pharmacy.Return.Process")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyReturnDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PharmacyReturnDto>>> ProcessReturn(
        Guid saleId,
        [FromBody] CreatePharmacyReturnRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_returnValidator, request, cancellationToken);
        var processed = await _pharmacyService.ProcessReturnAsync(saleId, request, cancellationToken);
        return CreatedResponse(nameof(GetSale), new { id = processed.PharmacySaleId }, processed, "Pharmacy return processed.");
    }

    [HttpGet("alerts")]
    [HasPermission("Pharmacy.Medicine.View")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyAlertsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PharmacyAlertsDto>>> GetAlerts(
        [FromQuery] Guid? hospitalId,
        [FromQuery] int expiryDaysThreshold = 30,
        CancellationToken cancellationToken = default)
    {
        return SuccessResponse(await _pharmacyService.GetAlertsAsync(hospitalId, expiryDaysThreshold, cancellationToken), "Pharmacy alerts retrieved.");
    }
}
