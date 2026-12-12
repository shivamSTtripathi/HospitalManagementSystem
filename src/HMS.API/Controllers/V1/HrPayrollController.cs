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
public sealed class HrPayrollController : BaseApiController
{
    private readonly IHrPayrollService _hrService;
    private readonly IValidator<ApplyStaffLeaveRequest> _leaveValidator;
    private readonly IValidator<UpsertSalaryStructureRequest> _salaryValidator;
    private readonly IValidator<RunPayrollRequest> _payrollValidator;

    public HrPayrollController(
        IHrPayrollService hrService,
        IValidator<ApplyStaffLeaveRequest> leaveValidator,
        IValidator<UpsertSalaryStructureRequest> salaryValidator,
        IValidator<RunPayrollRequest> payrollValidator)
    {
        _hrService = hrService;
        _leaveValidator = leaveValidator;
        _salaryValidator = salaryValidator;
        _payrollValidator = payrollValidator;
    }

    [HttpGet("leaves")]
    [HasPermission("HR.Employee.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StaffLeaveDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StaffLeaveDto>>>> GetLeaves(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? staffMemberId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _hrService.GetLeaveRequestsAsync(hospitalId, staffMemberId, cancellationToken), "Leave requests retrieved.");
    }

    [HttpPost("leaves")]
    [HasPermission("HR.Employee.View")]
    [ProducesResponseType(typeof(ApiResponse<StaffLeaveDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<StaffLeaveDto>>> ApplyLeave(
        [FromBody] ApplyStaffLeaveRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_leaveValidator, request, cancellationToken);
        var created = await _hrService.ApplyLeaveAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetLeaves), new { hospitalId = request.HospitalId, staffMemberId = created.StaffMemberId }, created, "Leave request submitted.");
    }

    [HttpPost("leaves/{id:guid}/decide")]
    [HasPermission("HR.Leave.Approve")]
    [ProducesResponseType(typeof(ApiResponse<StaffLeaveDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StaffLeaveDto>>> DecideLeave(
        Guid id,
        [FromBody] DecideStaffLeaveRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _hrService.DecideLeaveAsync(id, request, cancellationToken), "Leave decision recorded.");
    }

    [HttpGet("salary-structures")]
    [HasPermission("HR.Payroll.Manage")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SalaryStructureDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalaryStructureDto>>>> GetSalaries(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _hrService.GetSalaryStructuresAsync(hospitalId, cancellationToken), "Salary structures retrieved.");
    }

    [HttpPut("salary-structures")]
    [HasPermission("HR.Payroll.Manage")]
    [ProducesResponseType(typeof(ApiResponse<SalaryStructureDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SalaryStructureDto>>> UpsertSalary(
        [FromBody] UpsertSalaryStructureRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_salaryValidator, request, cancellationToken);
        return SuccessResponse(await _hrService.UpsertSalaryStructureAsync(request, cancellationToken), "Salary structure saved.");
    }

    [HttpGet("payroll-runs")]
    [HasPermission("HR.Payroll.Manage")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PayrollRunDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PayrollRunDto>>>> GetPayrolls(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _hrService.GetPayrollRunsAsync(hospitalId, cancellationToken), "Payroll runs retrieved.");
    }

    [HttpPost("payroll-runs")]
    [HasPermission("HR.Payroll.Manage")]
    [ProducesResponseType(typeof(ApiResponse<PayrollRunDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PayrollRunDto>>> RunPayroll(
        [FromBody] RunPayrollRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_payrollValidator, request, cancellationToken);
        var created = await _hrService.RunPayrollAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetPayrolls), new { hospitalId = created.HospitalId }, created, "Monthly payroll processed.");
    }
}
