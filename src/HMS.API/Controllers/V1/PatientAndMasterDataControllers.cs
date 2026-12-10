using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

[ApiVersion("1.0")]
[Authorize]
public sealed class PatientsController : BaseApiController
{
    private readonly IPatientService _patientService;
    private readonly IValidator<CreatePatientRequest> _createValidator;
    private readonly IValidator<UpdatePatientRequest> _updateValidator;

    public PatientsController(
        IPatientService patientService,
        IValidator<CreatePatientRequest> createValidator,
        IValidator<UpdatePatientRequest> updateValidator)
    {
        _patientService = patientService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Patients.Patient.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PatientDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<PatientDto>>>> GetPatients(
        [FromQuery] PatientListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _patientService.GetPatientsAsync(query, cancellationToken), "Patients retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Patients.Patient.View")]
    [ProducesResponseType(typeof(ApiResponse<PatientDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PatientDto>>> GetPatientById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _patientService.GetPatientByIdAsync(id, cancellationToken), "Patient profile retrieved.");
    }

    [HttpGet("duplicates/check")]
    [HasPermission("Patients.Patient.Create")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PatientDuplicateCandidateDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PatientDuplicateCandidateDto>>>> CheckDuplicates(
        [FromQuery] Guid hospitalId,
        [FromQuery] string fullName,
        [FromQuery] string contactNumber,
        [FromQuery] DateOnly? dateOfBirth,
        [FromQuery] string? gender,
        CancellationToken cancellationToken)
    {
        var candidates = await _patientService.CheckDuplicatesAsync(hospitalId, fullName, contactNumber, dateOfBirth, gender, cancellationToken);
        return SuccessResponse(candidates, "Duplicate check completed.");
    }

    [HttpPost]
    [HasPermission("Patients.Patient.Create")]
    [ProducesResponseType(typeof(ApiResponse<PatientRegistrationResultDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PatientRegistrationResultDto>>> RegisterPatient(
        [FromBody] CreatePatientRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var result = await _patientService.RegisterPatientAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetPatientById), new { id = result.Patient.Id, version = "1.0" }, result, "Patient registered successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Patients.Patient.Edit")]
    [ProducesResponseType(typeof(ApiResponse<PatientDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PatientDto>>> UpdatePatient(
        Guid id,
        [FromBody] UpdatePatientRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _patientService.UpdatePatientAsync(id, request, cancellationToken), "Patient profile updated.");
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("Patients.Patient.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> SetPatientStatus(
        Guid id,
        [FromBody] EntityStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _patientService.SetPatientStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("Patient record status updated.", HttpContext.TraceIdentifier));
    }

    [HttpGet("duplicates/reviews")]
    [HasPermission("Patients.Patient.Manage")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DuplicateReviewDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<DuplicateReviewDto>>>> GetDuplicateReviews(
        [FromQuery] Guid? hospitalId,
        [FromQuery] PagedRequest query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _patientService.GetDuplicateReviewsAsync(hospitalId, query, cancellationToken), "Duplicate reviews retrieved.");
    }

    [HttpPost("duplicates/reviews/{reviewId:guid}/resolve")]
    [HasPermission("Patients.Patient.Manage")]
    [ProducesResponseType(typeof(ApiResponse<DuplicateReviewDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DuplicateReviewDto>>> ResolveDuplicateReview(
        Guid reviewId,
        [FromBody] ResolveDuplicateReviewRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _patientService.ResolveDuplicateReviewAsync(reviewId, request, cancellationToken), "Duplicate review resolved.");
    }
}

[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/master-data")]
public sealed class MasterDataController : BaseApiController
{
    private readonly IMasterDataService _masterDataService;
    private readonly IValidator<CreateMasterDataValueRequest> _createValidator;

    public MasterDataController(
        IMasterDataService masterDataService,
        IValidator<CreateMasterDataValueRequest> createValidator)
    {
        _masterDataService = masterDataService;
        _createValidator = createValidator;
    }

    [HttpGet("categories")]
    [HasPermission("MasterData.MasterData.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MasterDataCategoryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MasterDataCategoryDto>>>> GetCategories(CancellationToken cancellationToken)
    {
        return SuccessResponse(await _masterDataService.GetCategoriesAsync(cancellationToken), "Master data categories retrieved.");
    }

    [HttpGet("values")]
    [HasPermission("MasterData.MasterData.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MasterDataValueDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<MasterDataValueDto>>>> GetValues(
        [FromQuery] MasterDataQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _masterDataService.GetValuesAsync(query, cancellationToken), "Master data values retrieved.");
    }

    [HttpPost("values")]
    [HasPermission("MasterData.MasterData.Manage")]
    [ProducesResponseType(typeof(ApiResponse<MasterDataValueDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<MasterDataValueDto>>> CreateValue(
        [FromBody] CreateMasterDataValueRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _masterDataService.CreateValueAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<MasterDataValueDto>.Ok(created, "Master data value created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("values/{id:guid}")]
    [HasPermission("MasterData.MasterData.Manage")]
    [ProducesResponseType(typeof(ApiResponse<MasterDataValueDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MasterDataValueDto>>> UpdateValue(
        Guid id,
        [FromBody] UpdateMasterDataValueRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _masterDataService.UpdateValueAsync(id, request, cancellationToken), "Master data value updated.");
    }

    [HttpDelete("values/{id:guid}")]
    [HasPermission("MasterData.MasterData.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> DeleteValue(Guid id, CancellationToken cancellationToken)
    {
        await _masterDataService.DeleteValueAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Master data value deleted.", HttpContext.TraceIdentifier));
    }
}
