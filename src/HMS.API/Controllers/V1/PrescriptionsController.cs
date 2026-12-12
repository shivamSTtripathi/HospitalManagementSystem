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
public sealed class PrescriptionsController : BaseApiController
{
    private readonly IPrescriptionService _prescriptionService;
    private readonly IValidator<CreatePrescriptionRequest> _createValidator;

    public PrescriptionsController(
        IPrescriptionService prescriptionService,
        IValidator<CreatePrescriptionRequest> createValidator)
    {
        _prescriptionService = prescriptionService;
        _createValidator = createValidator;
    }

    [HttpGet]
    [HasPermission("Prescriptions.Prescription.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PrescriptionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<PrescriptionDto>>>> GetPrescriptions(
        [FromQuery] PrescriptionListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _prescriptionService.GetPrescriptionsAsync(query, cancellationToken), "Prescriptions retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Prescriptions.Prescription.View")]
    [ProducesResponseType(typeof(ApiResponse<PrescriptionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PrescriptionDto>>> GetPrescriptionById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _prescriptionService.GetPrescriptionByIdAsync(id, cancellationToken), "Prescription retrieved.");
    }

    [HttpPost]
    [HasPermission("Prescriptions.Prescription.Create")]
    [ProducesResponseType(typeof(ApiResponse<PrescriptionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PrescriptionDto>>> CreatePrescription(
        [FromBody] CreatePrescriptionRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_createValidator, request, cancellationToken);
        var created = await _prescriptionService.CreatePrescriptionAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetPrescriptionById), new { id = created.Id }, created, "Electronic prescription created.");
    }

    [HttpPost("{id:guid}/approve")]
    [HasPermission("Prescriptions.Prescription.Approve")]
    [ProducesResponseType(typeof(ApiResponse<PrescriptionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PrescriptionDto>>> ApprovePrescription(
        Guid id,
        [FromBody] ApprovePrescriptionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _prescriptionService.ApprovePrescriptionAsync(id, request, cancellationToken), "Prescription approved.");
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("Prescriptions.Prescription.Create")]
    [ProducesResponseType(typeof(ApiResponse<PrescriptionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PrescriptionDto>>> CancelPrescription(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _prescriptionService.CancelPrescriptionAsync(id, cancellationToken), "Prescription cancelled.");
    }
}
