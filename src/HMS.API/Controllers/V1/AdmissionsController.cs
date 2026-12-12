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
public sealed class AdmissionsController : BaseApiController
{
    private readonly IIpdAdmissionService _admissionService;
    private readonly IValidator<CreateAdmissionRequest> _createValidator;
    private readonly IValidator<AllocateOrTransferBedRequest> _bedValidator;
    private readonly IValidator<CreateIpdProgressNoteRequest> _progressValidator;
    private readonly IValidator<PlanDischargeRequest> _planValidator;
    private readonly IValidator<FinalizeDischargeRequest> _finalizeValidator;

    public AdmissionsController(
        IIpdAdmissionService admissionService,
        IValidator<CreateAdmissionRequest> createValidator,
        IValidator<AllocateOrTransferBedRequest> bedValidator,
        IValidator<CreateIpdProgressNoteRequest> progressValidator,
        IValidator<PlanDischargeRequest> planValidator,
        IValidator<FinalizeDischargeRequest> finalizeValidator)
    {
        _admissionService = admissionService;
        _createValidator = createValidator;
        _bedValidator = bedValidator;
        _progressValidator = progressValidator;
        _planValidator = planValidator;
        _finalizeValidator = finalizeValidator;
    }

    [HttpGet]
    [HasPermission("IPD.Admission.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdmissionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AdmissionDto>>>> GetAdmissions(
        [FromQuery] AdmissionListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _admissionService.GetAdmissionsAsync(query, cancellationToken), "Admissions retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("IPD.Admission.View")]
    [ProducesResponseType(typeof(ApiResponse<AdmissionDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdmissionDetailDto>>> GetAdmissionById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _admissionService.GetAdmissionByIdAsync(id, cancellationToken), "Admission details retrieved.");
    }

    [HttpPost]
    [HasPermission("IPD.Admission.Create")]
    [ProducesResponseType(typeof(ApiResponse<AdmissionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AdmissionDto>>> CreateAdmission(
        [FromBody] CreateAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_createValidator, request, cancellationToken);
        var created = await _admissionService.CreateAdmissionAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetAdmissionById), new { id = created.Id }, created, "Inpatient admission registered.");
    }

    [HttpPost("{id:guid}/approve")]
    [HasPermission("IPD.Admission.Approve")]
    [ProducesResponseType(typeof(ApiResponse<AdmissionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdmissionDto>>> ApproveAdmission(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _admissionService.ApproveAdmissionAsync(id, cancellationToken), "Admission approved.");
    }

    [HttpPost("{admissionId:guid}/bed-allocation")]
    [HasPermission("Beds.Bed.Allocate")]
    [ProducesResponseType(typeof(ApiResponse<AdmissionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdmissionDto>>> AllocateOrTransferBed(
        Guid admissionId,
        [FromBody] AllocateOrTransferBedRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_bedValidator, request, cancellationToken);
        return SuccessResponse(await _admissionService.AllocateOrTransferBedAsync(admissionId, request, cancellationToken), "Bed allocation/transfer completed.");
    }

    [HttpPost("{admissionId:guid}/progress-notes")]
    [HasPermission("ClinicalRecords.Record.Create")]
    [ProducesResponseType(typeof(ApiResponse<IpdProgressNoteDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<IpdProgressNoteDto>>> AddProgressNote(
        Guid admissionId,
        [FromBody] CreateIpdProgressNoteRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_progressValidator, request, cancellationToken);
        var note = await _admissionService.AddProgressNoteAsync(admissionId, request, cancellationToken);
        return CreatedResponse(nameof(GetAdmissionById), new { id = admissionId }, note, "IPD progress note recorded.");
    }

    [HttpPost("{admissionId:guid}/discharge/plan")]
    [HasPermission("IPD.Admission.Discharge")]
    [ProducesResponseType(typeof(ApiResponse<DischargeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DischargeSummaryDto>>> PlanDischarge(
        Guid admissionId,
        [FromBody] PlanDischargeRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_planValidator, request, cancellationToken);
        return SuccessResponse(await _admissionService.PlanDischargeAsync(admissionId, request, cancellationToken), "Discharge plan initiated.");
    }

    [HttpPost("{admissionId:guid}/discharge/clearances/doctor")]
    [HasPermission("IPD.DischargeClearance.Doctor")]
    [ProducesResponseType(typeof(ApiResponse<DischargeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DischargeSummaryDto>>> GrantDoctorClearance(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _admissionService.GrantDischargeClearanceAsync(admissionId, "Doctor", cancellationToken), "Doctor discharge clearance granted.");
    }

    [HttpPost("{admissionId:guid}/discharge/clearances/nursing")]
    [HasPermission("IPD.DischargeClearance.Nursing")]
    [ProducesResponseType(typeof(ApiResponse<DischargeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DischargeSummaryDto>>> GrantNursingClearance(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _admissionService.GrantDischargeClearanceAsync(admissionId, "Nursing", cancellationToken), "Nursing discharge clearance granted.");
    }

    [HttpPost("{admissionId:guid}/discharge/clearances/pharmacy")]
    [HasPermission("IPD.DischargeClearance.Pharmacy")]
    [ProducesResponseType(typeof(ApiResponse<DischargeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DischargeSummaryDto>>> GrantPharmacyClearance(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _admissionService.GrantDischargeClearanceAsync(admissionId, "Pharmacy", cancellationToken), "Pharmacy discharge clearance granted.");
    }

    [HttpPost("{admissionId:guid}/discharge/clearances/billing")]
    [HasPermission("IPD.DischargeClearance.Billing")]
    [ProducesResponseType(typeof(ApiResponse<DischargeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DischargeSummaryDto>>> GrantBillingClearance(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _admissionService.GrantDischargeClearanceAsync(admissionId, "Billing", cancellationToken), "Billing discharge clearance granted.");
    }

    [HttpPost("{admissionId:guid}/discharge/finalize")]
    [HasPermission("IPD.Admission.Discharge")]
    [ProducesResponseType(typeof(ApiResponse<AdmissionDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdmissionDetailDto>>> FinalizeDischarge(
        Guid admissionId,
        [FromBody] FinalizeDischargeRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_finalizeValidator, request, cancellationToken);
        return SuccessResponse(await _admissionService.FinalizeDischargeAsync(admissionId, request, cancellationToken), "Patient discharged and bed released for cleaning.");
    }
}
