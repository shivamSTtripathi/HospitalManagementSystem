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
public sealed class EmergencyController : BaseApiController
{
    private readonly IEmergencyService _emergencyService;
    private readonly IValidator<RegisterEmergencyCaseRequest> _registerValidator;
    private readonly IValidator<RecordTriageRequest> _triageValidator;
    private readonly IValidator<AdmitEmergencyToIpdRequest> _admitValidator;
    private readonly IValidator<CloseEmergencyCaseRequest> _closeValidator;

    public EmergencyController(
        IEmergencyService emergencyService,
        IValidator<RegisterEmergencyCaseRequest> registerValidator,
        IValidator<RecordTriageRequest> triageValidator,
        IValidator<AdmitEmergencyToIpdRequest> admitValidator,
        IValidator<CloseEmergencyCaseRequest> closeValidator)
    {
        _emergencyService = emergencyService;
        _registerValidator = registerValidator;
        _triageValidator = triageValidator;
        _admitValidator = admitValidator;
        _closeValidator = closeValidator;
    }

    [HttpGet]
    [HasPermission("Emergency.Case.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EmergencyCaseDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<EmergencyCaseDto>>>> GetEmergencyCases(
        [FromQuery] EmergencyListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _emergencyService.GetEmergencyCasesAsync(query, cancellationToken), "Emergency cases retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Emergency.Case.View")]
    [ProducesResponseType(typeof(ApiResponse<EmergencyCaseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<EmergencyCaseDto>>> GetEmergencyCaseById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _emergencyService.GetEmergencyCaseByIdAsync(id, cancellationToken), "Emergency case retrieved.");
    }

    [HttpPost]
    [HasPermission("Emergency.Case.Register")]
    [ProducesResponseType(typeof(ApiResponse<EmergencyCaseDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<EmergencyCaseDto>>> RegisterEmergencyCase(
        [FromBody] RegisterEmergencyCaseRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_registerValidator, request, cancellationToken);
        var created = await _emergencyService.RegisterEmergencyCaseAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetEmergencyCaseById), new { id = created.Id }, created, "Emergency case registered.");
    }

    [HttpPost("{emergencyCaseId:guid}/triage")]
    [HasPermission("Emergency.Triage.Record")]
    [ProducesResponseType(typeof(ApiResponse<EmergencyCaseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<EmergencyCaseDto>>> RecordTriage(
        Guid emergencyCaseId,
        [FromBody] RecordTriageRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_triageValidator, request, cancellationToken);
        return SuccessResponse(await _emergencyService.RecordTriageAsync(emergencyCaseId, request, cancellationToken), "Triage assessment recorded.");
    }

    [HttpPost("{emergencyCaseId:guid}/treatment")]
    [HasPermission("Emergency.Treatment.Manage")]
    [ProducesResponseType(typeof(ApiResponse<EmergencyCaseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<EmergencyCaseDto>>> UpdateTreatment(
        Guid emergencyCaseId,
        [FromBody] UpdateEmergencyTreatmentRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _emergencyService.UpdateTreatmentAsync(emergencyCaseId, request, cancellationToken), "Emergency treatment updated.");
    }

    [HttpPost("{emergencyCaseId:guid}/admit-to-ipd")]
    [HasPermission("Emergency.Treatment.Manage")]
    [ProducesResponseType(typeof(ApiResponse<AdmissionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AdmissionDto>>> AdmitToIpd(
        Guid emergencyCaseId,
        [FromBody] AdmitEmergencyToIpdRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_admitValidator, request, cancellationToken);
        var admission = await _emergencyService.AdmitToIpdAsync(emergencyCaseId, request, cancellationToken);
        return CreatedAtAction(
            nameof(AdmissionsController.GetAdmissionById),
            "Admissions",
            new { id = admission.Id },
            ApiResponse<AdmissionDto>.Ok(admission, "Emergency case converted to IPD admission.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{emergencyCaseId:guid}/close")]
    [HasPermission("Emergency.Case.Close")]
    [ProducesResponseType(typeof(ApiResponse<EmergencyCaseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<EmergencyCaseDto>>> CloseEmergencyCase(
        Guid emergencyCaseId,
        [FromBody] CloseEmergencyCaseRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_closeValidator, request, cancellationToken);
        return SuccessResponse(await _emergencyService.CloseEmergencyCaseAsync(emergencyCaseId, request, cancellationToken), "Emergency case closed.");
    }
}
