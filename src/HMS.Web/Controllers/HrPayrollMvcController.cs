using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class HrPayrollController : Controller
{
    private readonly IHrPayrollService _hrService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IStaffService _staffService;
    private readonly IValidator<ApplyStaffLeaveRequest> _leaveValidator;
    private readonly IValidator<UpsertSalaryStructureRequest> _salaryValidator;
    private readonly IValidator<RunPayrollRequest> _payrollValidator;

    public HrPayrollController(
        IHrPayrollService hrService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IStaffService staffService,
        IValidator<ApplyStaffLeaveRequest> leaveValidator,
        IValidator<UpsertSalaryStructureRequest> salaryValidator,
        IValidator<RunPayrollRequest> payrollValidator)
    {
        _hrService = hrService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _staffService = staffService;
        _leaveValidator = leaveValidator;
        _salaryValidator = salaryValidator;
        _payrollValidator = payrollValidator;
    }

    [HttpGet]
    [HasPermission("HR.Employee.View")]
    public async Task<IActionResult> Index(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;

        return View(new HrPayrollIndexViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Staff = (await _staffService.GetStaffAsync(new StaffListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items,
            Leaves = await _hrService.GetLeaveRequestsAsync(selectedHospitalId, null, cancellationToken),
            Salaries = await _hrService.GetSalaryStructuresAsync(selectedHospitalId, cancellationToken),
            PayrollRuns = await _hrService.GetPayrollRunsAsync(selectedHospitalId, cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("HR.Employee.View")]
    public async Task<IActionResult> ApplyLeave(ApplyStaffLeaveRequest request, CancellationToken cancellationToken)
    {
        var val = await _leaveValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            await _hrService.ApplyLeaveAsync(request, cancellationToken);
            TempData["Success"] = "Leave request submitted.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("HR.Leave.Approve")]
    public async Task<IActionResult> DecideLeave(Guid id, DecideStaffLeaveRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            var decided = await _hrService.DecideLeaveAsync(id, request, cancellationToken);
            TempData["Success"] = $"Leave {decided.Status}.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("HR.Payroll.Manage")]
    public async Task<IActionResult> UpsertSalary(UpsertSalaryStructureRequest request, Guid? branchId, CancellationToken cancellationToken)
    {
        var val = await _salaryValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId });
        }

        try
        {
            await _hrService.UpsertSalaryStructureAsync(request, cancellationToken);
            TempData["Success"] = "Salary structure saved.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("HR.Payroll.Manage")]
    public async Task<IActionResult> RunPayroll(RunPayrollRequest request, CancellationToken cancellationToken)
    {
        var val = await _payrollValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var run = await _hrService.RunPayrollAsync(request, cancellationToken);
            TempData["Success"] = $"Payroll {run.PayrollNumber} processed (Net: {run.TotalNetPay:N2}).";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }
}
