using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Hr;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase9;

public sealed class HrPayrollService : IHrPayrollService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public HrPayrollService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<StaffLeaveDto>> GetLeaveRequestsAsync(Guid? hospitalId, Guid? staffMemberId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.StaffLeaveRequests.AsNoTracking().Include(l => l.StaffMember).AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(l => allowed.Contains(l.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListStaffLeaves", cancellationToken);
            q = q.Where(l => l.HospitalId == hospitalId.Value);
        }

        if (staffMemberId.HasValue) q = q.Where(l => l.StaffMemberId == staffMemberId.Value);

        var rows = await q.OrderByDescending(l => l.StartDate).ToListAsync(cancellationToken);
        return rows.Select(l => new StaffLeaveDto
        {
            Id = l.Id,
            StaffMemberId = l.StaffMemberId,
            StaffName = l.StaffMember.FullName,
            LeaveType = l.LeaveType,
            StartDate = l.StartDate,
            EndDate = l.EndDate,
            DaysCount = l.DaysCount,
            Reason = l.Reason,
            Status = l.Status,
            DecidedBy = l.DecidedBy
        }).ToList();
    }

    public async Task<StaffLeaveDto> ApplyLeaveAsync(ApplyStaffLeaveRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "ApplyStaffLeave", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "ApplyStaffLeave", cancellationToken);

        var staff = await _dbContext.StaffMembers.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.StaffMemberId && s.HospitalId == request.HospitalId && s.IsActive, cancellationToken)
            ?? throw new ValidationAppException(["Staff member not found or inactive."]);

        var days = (request.EndDate.DayNumber - request.StartDate.DayNumber) + 1;
        var leave = new StaffLeaveRequest
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            StaffMemberId = staff.Id,
            LeaveType = request.LeaveType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            DaysCount = days,
            Reason = request.Reason.Trim(),
            Status = LeaveRequestStatus.Pending
        };

        _dbContext.StaffLeaveRequests.Add(leave);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetLeaveRequestsAsync(request.HospitalId, staff.Id, cancellationToken)).First(x => x.Id == leave.Id);
    }

    public async Task<StaffLeaveDto> DecideLeaveAsync(Guid leaveId, DecideStaffLeaveRequest request, CancellationToken cancellationToken = default)
    {
        var leave = await _dbContext.StaffLeaveRequests.FirstOrDefaultAsync(l => l.Id == leaveId, cancellationToken)
            ?? throw new NotFoundException("StaffLeaveRequest", leaveId);

        await _tenantScope.EnsureHospitalAccessAsync(leave.HospitalId, "DecideStaffLeave", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(leave.HospitalId, leave.BranchId, "DecideStaffLeave", cancellationToken);

        if (leave.Status != LeaveRequestStatus.Pending)
            throw new ConflictException($"Leave request is already {leave.Status}.");

        leave.Status = request.Approve ? LeaveRequestStatus.Approved : LeaveRequestStatus.Rejected;
        leave.DecidedBy = _currentUser.UserName ?? _currentUser.UserId;
        leave.DecidedAtUtc = _dateTime.UtcNow;
        leave.DecisionNotes = request.DecisionNotes?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "HR", request.Approve ? "STAFF_LEAVE_APPROVED" : "STAFF_LEAVE_REJECTED", "StaffLeaveRequest", leave.Id.ToString(),
            $"Staff leave {leave.Status} ({leave.LeaveType} {leave.DaysCount}d)",
            AuditActionStatus.Success, hospitalId: leave.HospitalId, branchId: leave.BranchId, cancellationToken: cancellationToken);

        return (await GetLeaveRequestsAsync(leave.HospitalId, leave.StaffMemberId, cancellationToken)).First(x => x.Id == leave.Id);
    }

    public async Task<IReadOnlyList<SalaryStructureDto>> GetSalaryStructuresAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.SalaryStructures.AsNoTracking().Include(s => s.StaffMember).AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(s => allowed.Contains(s.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListSalaryStructures", cancellationToken);
            q = q.Where(s => s.HospitalId == hospitalId.Value);
        }

        return await q.OrderBy(s => s.StaffMember.FullName)
            .Select(s => new SalaryStructureDto
            {
                Id = s.Id,
                StaffMemberId = s.StaffMemberId,
                StaffName = s.StaffMember.FullName,
                BasicSalary = s.BasicSalary,
                HraAllowance = s.HraAllowance,
                MedicalAllowance = s.MedicalAllowance,
                OtherAllowances = s.OtherAllowances,
                TaxDeduction = s.TaxDeduction,
                PfDeduction = s.PfDeduction,
                NetMonthlyPay = s.NetMonthlyPay
            }).ToListAsync(cancellationToken);
    }

    public async Task<SalaryStructureDto> UpsertSalaryStructureAsync(UpsertSalaryStructureRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "UpsertSalaryStructure", cancellationToken);

        var staffOk = await _dbContext.StaffMembers.AnyAsync(s => s.Id == request.StaffMemberId && s.HospitalId == request.HospitalId && s.IsActive, cancellationToken);
        if (!staffOk) throw new ValidationAppException(["Staff member not found or inactive."]);

        var gross = request.BasicSalary + request.HraAllowance + request.MedicalAllowance + request.OtherAllowances;
        var ded = request.TaxDeduction + request.PfDeduction;
        var net = Math.Max(0m, Math.Round(gross - ded, 2));

        var existing = await _dbContext.SalaryStructures
            .FirstOrDefaultAsync(s => s.HospitalId == request.HospitalId && s.StaffMemberId == request.StaffMemberId, cancellationToken);

        if (existing == null)
        {
            existing = new SalaryStructure
            {
                HospitalId = request.HospitalId,
                StaffMemberId = request.StaffMemberId,
                BasicSalary = request.BasicSalary,
                HraAllowance = request.HraAllowance,
                MedicalAllowance = request.MedicalAllowance,
                OtherAllowances = request.OtherAllowances,
                TaxDeduction = request.TaxDeduction,
                PfDeduction = request.PfDeduction,
                NetMonthlyPay = net,
                EffectiveFrom = request.EffectiveFrom,
                IsActive = true
            };
            _dbContext.SalaryStructures.Add(existing);
        }
        else
        {
            existing.BasicSalary = request.BasicSalary;
            existing.HraAllowance = request.HraAllowance;
            existing.MedicalAllowance = request.MedicalAllowance;
            existing.OtherAllowances = request.OtherAllowances;
            existing.TaxDeduction = request.TaxDeduction;
            existing.PfDeduction = request.PfDeduction;
            existing.NetMonthlyPay = net;
            existing.EffectiveFrom = request.EffectiveFrom;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetSalaryStructuresAsync(request.HospitalId, cancellationToken)).First(s => s.StaffMemberId == request.StaffMemberId);
    }

    public async Task<IReadOnlyList<PayrollRunDto>> GetPayrollRunsAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.PayrollRuns.AsNoTracking()
            .Include(r => r.Payslips).ThenInclude(p => p.StaffMember)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(r => allowed.Contains(r.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListPayrollRuns", cancellationToken);
            q = q.Where(r => r.HospitalId == hospitalId.Value);
        }

        var rows = await q.OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).ToListAsync(cancellationToken);
        return rows.Select(MapPayrollDto).ToList();
    }

    public async Task<PayrollRunDto> RunPayrollAsync(RunPayrollRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "RunPayroll", cancellationToken);
        if (request.BranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId.Value, "RunPayroll", cancellationToken);

        if (await _dbContext.PayrollRuns.AnyAsync(r => r.HospitalId == request.HospitalId && r.Year == request.Year && r.Month == request.Month && r.BranchId == request.BranchId, cancellationToken))
            throw new ConflictException($"Payroll for {request.Year}-{request.Month:D2} has already been processed.", "DUPLICATE_PAYROLL_RUN");

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var structs = await _dbContext.SalaryStructures.AsNoTracking()
                .Include(s => s.StaffMember)
                .Where(s => s.HospitalId == request.HospitalId && s.IsActive && s.StaffMember.IsActive
                            && (!request.BranchId.HasValue || s.StaffMember.BranchId == request.BranchId.Value))
                .ToListAsync(ct);

            if (structs.Count == 0)
                throw new ConflictException("No active staff salary structures found for payroll execution.", "NO_SALARY_STRUCTURES");

            var monthStart = new DateOnly(request.Year, request.Month, 1);
            var monthEnd = new DateOnly(request.Year, request.Month, DateTime.DaysInMonth(request.Year, request.Month));

            var unpaidLeaves = await _dbContext.StaffLeaveRequests.AsNoTracking()
                .Where(l => l.HospitalId == request.HospitalId
                            && l.LeaveType == LeaveType.Unpaid
                            && l.Status == LeaveRequestStatus.Approved
                            && l.StartDate >= monthStart && l.EndDate <= monthEnd)
                .GroupBy(l => l.StaffMemberId)
                .Select(g => new { StaffMemberId = g.Key, Days = g.Sum(x => x.DaysCount) })
                .ToDictionaryAsync(x => x.StaffMemberId, x => x.Days, ct);

            var payNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "HR_PAYROLL_NO", $"{hospital.Code}-PAY-{request.Year}{request.Month:D2}", $"{request.Year}{request.Month:D2}", padWidth: 4, ct);

            var run = new PayrollRun
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                PayrollNumber = payNo,
                Year = request.Year,
                Month = request.Month,
                Status = PayrollRunStatus.Processed,
                ProcessedAtUtc = _dateTime.UtcNow,
                ProcessedBy = _currentUser.UserName ?? _currentUser.UserId
            };

            decimal totalGross = 0m, totalDed = 0m, totalNet = 0m;
            foreach (var st in structs)
            {
                var unpaidDays = unpaidLeaves.TryGetValue(st.StaffMemberId, out var d) ? Math.Min(30, d) : 0;
                var gross = st.BasicSalary + st.HraAllowance + st.MedicalAllowance + st.OtherAllowances;
                var leavePenalty = Math.Round((gross / 30m) * unpaidDays, 2);
                var ded = st.TaxDeduction + st.PfDeduction + leavePenalty;
                var net = Math.Max(0m, Math.Round(gross - ded, 2));

                totalGross += gross;
                totalDed += ded;
                totalNet += net;

                run.Payslips.Add(new Payslip
                {
                    StaffMemberId = st.StaffMemberId,
                    WorkingDays = 30 - unpaidDays,
                    UnpaidLeaveDays = unpaidDays,
                    GrossEarnings = gross,
                    TotalDeductions = ded,
                    NetPay = net
                });
            }

            run.TotalGrossPay = totalGross;
            run.TotalDeductions = totalDed;
            run.TotalNetPay = totalNet;

            _dbContext.PayrollRuns.Add(run);
            await _dbContext.SaveChangesAsync(ct);
            return run.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "HR", "PAYROLL_RUN_PROCESSED", "PayrollRun", id.ToString(),
            $"Processed monthly payroll for {request.Year}-{request.Month:D2}",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return (await GetPayrollRunsAsync(request.HospitalId, cancellationToken)).First(r => r.Id == id);
    }

    private static PayrollRunDto MapPayrollDto(PayrollRun r) => new()
    {
        Id = r.Id,
        HospitalId = r.HospitalId,
        PayrollNumber = r.PayrollNumber,
        Year = r.Year,
        Month = r.Month,
        Status = r.Status,
        TotalGrossPay = r.TotalGrossPay,
        TotalDeductions = r.TotalDeductions,
        TotalNetPay = r.TotalNetPay,
        ProcessedAtUtc = r.ProcessedAtUtc,
        Payslips = r.Payslips.Select(p => new PayslipDto
        {
            Id = p.Id,
            StaffMemberId = p.StaffMemberId,
            StaffName = p.StaffMember.FullName,
            WorkingDays = p.WorkingDays,
            UnpaidLeaveDays = p.UnpaidLeaveDays,
            GrossEarnings = p.GrossEarnings,
            TotalDeductions = p.TotalDeductions,
            NetPay = p.NetPay
        }).ToList()
    };
}
