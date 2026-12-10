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
public sealed class DoctorsController : BaseApiController
{
    private readonly IDoctorService _doctorService;
    private readonly IValidator<CreateDoctorRequest> _createValidator;
    private readonly IValidator<UpdateDoctorRequest> _updateValidator;

    public DoctorsController(
        IDoctorService doctorService,
        IValidator<CreateDoctorRequest> createValidator,
        IValidator<UpdateDoctorRequest> updateValidator)
    {
        _doctorService = doctorService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Doctors.Doctor.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DoctorDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<DoctorDto>>>> GetDoctors(
        [FromQuery] DoctorListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _doctorService.GetDoctorsAsync(query, cancellationToken), "Doctors retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Doctors.Doctor.View")]
    [ProducesResponseType(typeof(ApiResponse<DoctorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DoctorDto>>> GetDoctorById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _doctorService.GetDoctorByIdAsync(id, cancellationToken), "Doctor profile retrieved.");
    }

    [HttpPost]
    [HasPermission("Doctors.Doctor.Create")]
    [ProducesResponseType(typeof(ApiResponse<DoctorDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<DoctorDto>>> CreateDoctor(
        [FromBody] CreateDoctorRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _doctorService.CreateDoctorAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetDoctorById), new { id = created.Id, version = "1.0" }, created, "Doctor registered successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Doctors.Doctor.Edit")]
    [ProducesResponseType(typeof(ApiResponse<DoctorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DoctorDto>>> UpdateDoctor(
        Guid id,
        [FromBody] UpdateDoctorRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _doctorService.UpdateDoctorAsync(id, request, cancellationToken), "Doctor profile updated.");
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("Doctors.Doctor.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> SetDoctorStatus(
        Guid id,
        [FromBody] EntityStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _doctorService.SetDoctorStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("Doctor status updated.", HttpContext.TraceIdentifier));
    }
}

[ApiVersion("1.0")]
[Authorize]
public sealed class StaffController : BaseApiController
{
    private readonly IStaffService _staffService;
    private readonly IValidator<CreateStaffMemberRequest> _createValidator;
    private readonly IValidator<UpdateStaffMemberRequest> _updateValidator;

    public StaffController(
        IStaffService staffService,
        IValidator<CreateStaffMemberRequest> createValidator,
        IValidator<UpdateStaffMemberRequest> updateValidator)
    {
        _staffService = staffService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Staff.Staff.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<StaffMemberDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<StaffMemberDto>>>> GetStaff(
        [FromQuery] StaffListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _staffService.GetStaffAsync(query, cancellationToken), "Staff members retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Staff.Staff.View")]
    [ProducesResponseType(typeof(ApiResponse<StaffMemberDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StaffMemberDto>>> GetStaffById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _staffService.GetStaffByIdAsync(id, cancellationToken), "Staff member profile retrieved.");
    }

    [HttpPost]
    [HasPermission("Staff.Staff.Create")]
    [ProducesResponseType(typeof(ApiResponse<StaffMemberDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<StaffMemberDto>>> CreateStaff(
        [FromBody] CreateStaffMemberRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _staffService.CreateStaffAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetStaffById), new { id = created.Id, version = "1.0" }, created, "Staff member registered successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Staff.Staff.Edit")]
    [ProducesResponseType(typeof(ApiResponse<StaffMemberDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StaffMemberDto>>> UpdateStaff(
        Guid id,
        [FromBody] UpdateStaffMemberRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _staffService.UpdateStaffAsync(id, request, cancellationToken), "Staff member updated.");
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("Staff.Staff.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> SetStaffStatus(
        Guid id,
        [FromBody] EntityStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _staffService.SetStaffStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("Staff status updated.", HttpContext.TraceIdentifier));
    }
}
