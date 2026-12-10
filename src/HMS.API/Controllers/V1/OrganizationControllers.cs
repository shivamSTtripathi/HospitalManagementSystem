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
public sealed class HospitalsController : BaseApiController
{
    private readonly IHospitalService _hospitalService;
    private readonly IValidator<CreateHospitalRequest> _createValidator;
    private readonly IValidator<UpdateHospitalRequest> _updateValidator;

    public HospitalsController(
        IHospitalService hospitalService,
        IValidator<CreateHospitalRequest> createValidator,
        IValidator<UpdateHospitalRequest> updateValidator)
    {
        _hospitalService = hospitalService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Hospitals.Hospital.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<HospitalDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<HospitalDto>>>> GetHospitals(
        [FromQuery] HospitalListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _hospitalService.GetHospitalsAsync(query, cancellationToken), "Hospitals retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Hospitals.Hospital.View")]
    [ProducesResponseType(typeof(ApiResponse<HospitalDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<HospitalDto>>> GetHospitalById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _hospitalService.GetHospitalByIdAsync(id, cancellationToken), "Hospital details retrieved.");
    }

    [HttpPost]
    [HasPermission("Hospitals.Hospital.Create")]
    [ProducesResponseType(typeof(ApiResponse<HospitalDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<HospitalDto>>> CreateHospital(
        [FromBody] CreateHospitalRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _hospitalService.CreateHospitalAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetHospitalById), new { id = created.Id, version = "1.0" }, created, "Hospital created successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Hospitals.Hospital.Edit")]
    [ProducesResponseType(typeof(ApiResponse<HospitalDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<HospitalDto>>> UpdateHospital(
        Guid id,
        [FromBody] UpdateHospitalRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _hospitalService.UpdateHospitalAsync(id, request, cancellationToken), "Hospital updated successfully.");
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("Hospitals.Hospital.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> SetHospitalStatus(
        Guid id,
        [FromBody] EntityStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _hospitalService.SetHospitalStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("Hospital status updated.", HttpContext.TraceIdentifier));
    }
}

[ApiVersion("1.0")]
[Authorize]
public sealed class BranchesController : BaseApiController
{
    private readonly IBranchService _branchService;
    private readonly IValidator<CreateBranchRequest> _createValidator;
    private readonly IValidator<UpdateBranchRequest> _updateValidator;

    public BranchesController(
        IBranchService branchService,
        IValidator<CreateBranchRequest> createValidator,
        IValidator<UpdateBranchRequest> updateValidator)
    {
        _branchService = branchService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Branches.Branch.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BranchDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchDto>>>> GetBranches(
        [FromQuery] BranchListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _branchService.GetBranchesAsync(query, cancellationToken), "Branches retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Branches.Branch.View")]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> GetBranchById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _branchService.GetBranchByIdAsync(id, cancellationToken), "Branch details retrieved.");
    }

    [HttpPost]
    [HasPermission("Branches.Branch.Create")]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> CreateBranch(
        [FromBody] CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _branchService.CreateBranchAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetBranchById), new { id = created.Id, version = "1.0" }, created, "Branch created successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Branches.Branch.Edit")]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> UpdateBranch(
        Guid id,
        [FromBody] UpdateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _branchService.UpdateBranchAsync(id, request, cancellationToken), "Branch updated successfully.");
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("Branches.Branch.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> SetBranchStatus(
        Guid id,
        [FromBody] EntityStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _branchService.SetBranchStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("Branch status updated.", HttpContext.TraceIdentifier));
    }
}

[ApiVersion("1.0")]
[Authorize]
public sealed class DepartmentsController : BaseApiController
{
    private readonly IDepartmentService _departmentService;
    private readonly IValidator<CreateDepartmentRequest> _createValidator;
    private readonly IValidator<UpdateDepartmentRequest> _updateValidator;

    public DepartmentsController(
        IDepartmentService departmentService,
        IValidator<CreateDepartmentRequest> createValidator,
        IValidator<UpdateDepartmentRequest> updateValidator)
    {
        _departmentService = departmentService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Departments.Department.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DepartmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<DepartmentDto>>>> GetDepartments(
        [FromQuery] DepartmentListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _departmentService.GetDepartmentsAsync(query, cancellationToken), "Departments retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Departments.Department.View")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> GetDepartmentById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _departmentService.GetDepartmentByIdAsync(id, cancellationToken), "Department details retrieved.");
    }

    [HttpPost]
    [HasPermission("Departments.Department.Create")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> CreateDepartment(
        [FromBody] CreateDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _departmentService.CreateDepartmentAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetDepartmentById), new { id = created.Id, version = "1.0" }, created, "Department created successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Departments.Department.Edit")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> UpdateDepartment(
        Guid id,
        [FromBody] UpdateDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _departmentService.UpdateDepartmentAsync(id, request, cancellationToken), "Department updated successfully.");
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("Departments.Department.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> SetDepartmentStatus(
        Guid id,
        [FromBody] EntityStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _departmentService.SetDepartmentStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("Department status updated.", HttpContext.TraceIdentifier));
    }
}
