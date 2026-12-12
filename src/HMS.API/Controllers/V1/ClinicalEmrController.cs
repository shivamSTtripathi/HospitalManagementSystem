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
[Route("api/v{version:apiVersion}/clinical-emr")]
public sealed class ClinicalEmrController : BaseApiController
{
    private readonly IClinicalEmrService _emrService;
    private readonly IValidator<CreatePatientAllergyRequest> _allergyValidator;
    private readonly IValidator<CreateClinicalRecordRequest> _createRecordValidator;
    private readonly IValidator<UpdateClinicalRecordRequest> _updateRecordValidator;
    private readonly IValidator<AmendClinicalRecordRequest> _amendRecordValidator;

    public ClinicalEmrController(
        IClinicalEmrService emrService,
        IValidator<CreatePatientAllergyRequest> allergyValidator,
        IValidator<CreateClinicalRecordRequest> createRecordValidator,
        IValidator<UpdateClinicalRecordRequest> updateRecordValidator,
        IValidator<AmendClinicalRecordRequest> amendRecordValidator)
    {
        _emrService = emrService;
        _allergyValidator = allergyValidator;
        _createRecordValidator = createRecordValidator;
        _updateRecordValidator = updateRecordValidator;
        _amendRecordValidator = amendRecordValidator;
    }

    [HttpGet("patients/{patientId:guid}/allergies")]
    [HasPermission("ClinicalRecords.Allergy.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PatientAllergyDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PatientAllergyDto>>>> GetPatientAllergies(Guid patientId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _emrService.GetPatientAllergiesAsync(patientId, cancellationToken), "Patient allergies retrieved.");
    }

    [HttpPost("allergies")]
    [HasPermission("ClinicalRecords.Allergy.Manage")]
    [ProducesResponseType(typeof(ApiResponse<PatientAllergyDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PatientAllergyDto>>> AddPatientAllergy(
        [FromBody] CreatePatientAllergyRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_allergyValidator, request, cancellationToken);
        var created = await _emrService.AddPatientAllergyAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetPatientAllergies), new { patientId = created.PatientId }, created, "Patient allergy recorded.");
    }

    [HttpDelete("allergies/{id:guid}")]
    [HasPermission("ClinicalRecords.Allergy.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> DeactivatePatientAllergy(Guid id, CancellationToken cancellationToken)
    {
        await _emrService.DeactivatePatientAllergyAsync(id, cancellationToken);
        return SuccessResponse<object?>(null, "Patient allergy deactivated.");
    }

    [HttpGet("records")]
    [HasPermission("ClinicalRecords.Record.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ClinicalRecordDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ClinicalRecordDto>>>> GetClinicalRecords(
        [FromQuery] ClinicalRecordListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _emrService.GetClinicalRecordsAsync(query, cancellationToken), "Clinical records retrieved.");
    }

    [HttpGet("records/{id:guid}")]
    [HasPermission("ClinicalRecords.Record.View")]
    [ProducesResponseType(typeof(ApiResponse<ClinicalRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ClinicalRecordDto>>> GetClinicalRecordById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _emrService.GetClinicalRecordByIdAsync(id, cancellationToken), "Clinical record retrieved.");
    }

    [HttpPost("records")]
    [HasPermission("ClinicalRecords.Record.Create")]
    [ProducesResponseType(typeof(ApiResponse<ClinicalRecordDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ClinicalRecordDto>>> CreateClinicalRecord(
        [FromBody] CreateClinicalRecordRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_createRecordValidator, request, cancellationToken);
        var created = await _emrService.CreateClinicalRecordAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetClinicalRecordById), new { id = created.Id }, created, "Clinical record draft created.");
    }

    [HttpPut("records/{id:guid}")]
    [HasPermission("ClinicalRecords.Record.Edit")]
    [ProducesResponseType(typeof(ApiResponse<ClinicalRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ClinicalRecordDto>>> UpdateDraftClinicalRecord(
        Guid id,
        [FromBody] UpdateClinicalRecordRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_updateRecordValidator, request, cancellationToken);
        return SuccessResponse(await _emrService.UpdateDraftClinicalRecordAsync(id, request, cancellationToken), "Clinical record draft updated.");
    }

    [HttpPost("records/{id:guid}/sign")]
    [HasPermission("ClinicalRecords.Record.Sign")]
    [ProducesResponseType(typeof(ApiResponse<ClinicalRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ClinicalRecordDto>>> SignClinicalRecord(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _emrService.SignClinicalRecordAsync(id, cancellationToken), "Clinical record signed and locked.");
    }

    [HttpPost("records/{id:guid}/amend")]
    [HasPermission("ClinicalRecords.Record.Amend")]
    [ProducesResponseType(typeof(ApiResponse<ClinicalRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ClinicalRecordDto>>> AmendClinicalRecord(
        Guid id,
        [FromBody] AmendClinicalRecordRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_amendRecordValidator, request, cancellationToken);
        return SuccessResponse(await _emrService.AmendClinicalRecordAsync(id, request, cancellationToken), "Audited clinical record amendment recorded.");
    }
}
