using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.OperationTheatre;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase9;

public sealed class OperationTheatreService : IOperationTheatreService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public OperationTheatreService(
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

    public async Task<IReadOnlyList<OperatingTheatreDto>> GetTheatresAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.OperatingTheatres.AsNoTracking().Include(t => t.Branch).AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(t => allowed.Contains(t.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListOperatingTheatres", cancellationToken);
            q = q.Where(t => t.HospitalId == hospitalId.Value);
        }

        if (branchId.HasValue) q = q.Where(t => t.BranchId == branchId.Value);

        return await q.OrderBy(t => t.Code)
            .Select(t => new OperatingTheatreDto
            {
                Id = t.Id,
                HospitalId = t.HospitalId,
                BranchId = t.BranchId,
                BranchName = t.Branch.Name,
                Code = t.Code,
                Name = t.Name,
                TheatreType = t.TheatreType,
                Status = t.Status,
                IsActive = t.IsActive
            }).ToListAsync(cancellationToken);
    }

    public async Task<OperatingTheatreDto> CreateTheatreAsync(CreateOperatingTheatreRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateOperatingTheatre", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateOperatingTheatre", cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.OperatingTheatres.AnyAsync(t => t.BranchId == request.BranchId && t.Code == code, cancellationToken))
            throw new ConflictException($"Operating theatre '{code}' already exists in this branch.", "DUPLICATE_OT_CODE");

        var branchOk = await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, cancellationToken);
        if (!branchOk) throw new ValidationAppException(["Branch not found or inactive."]);

        var ot = new OperatingTheatre
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            Code = code,
            Name = request.Name.Trim(),
            TheatreType = request.TheatreType.Trim(),
            Status = OperatingTheatreStatus.Available,
            IsActive = true
        };

        _dbContext.OperatingTheatres.Add(ot);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetTheatresAsync(request.HospitalId, request.BranchId, cancellationToken)).First(t => t.Id == ot.Id);
    }

    public async Task<IReadOnlyList<SurgeryScheduleDto>> GetSurgeriesAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = BaseSurgeryQuery();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(s => allowed.Contains(s.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListSurgeries", cancellationToken);
            q = q.Where(s => s.HospitalId == hospitalId.Value);
        }

        if (branchId.HasValue) q = q.Where(s => s.BranchId == branchId.Value);

        var rows = await q.OrderByDescending(s => s.ScheduledStartUtc).ToListAsync(cancellationToken);
        return rows.Select(MapSurgeryDto).ToList();
    }

    public async Task<SurgeryScheduleDto> ScheduleSurgeryAsync(ScheduleSurgeryRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "ScheduleSurgery", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "ScheduleSurgery", cancellationToken);

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var otOk = await _dbContext.OperatingTheatres.AnyAsync(
                t => t.Id == request.OperatingTheatreId && t.HospitalId == request.HospitalId && t.BranchId == request.BranchId && t.IsActive, ct);
            if (!otOk) throw new ValidationAppException(["Operating theatre not found in the specified hospital/branch."]);

            var patientOk = await _dbContext.Patients.AnyAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct);
            if (!patientOk) throw new ValidationAppException(["Patient not found or inactive."]);

            var surgeonOk = await _dbContext.Doctors.AnyAsync(d => d.Id == request.LeadSurgeonDoctorId && d.HospitalId == request.HospitalId && d.IsActive, ct);
            if (!surgeonOk) throw new ValidationAppException(["Lead surgeon not found or inactive."]);

            var startUtc = request.ScheduledStartUtc.ToUniversalTime();
            var endUtc = request.ScheduledEndUtc.ToUniversalTime();

            var conflict = await _dbContext.SurgerySchedules.AnyAsync(
                s => s.OperatingTheatreId == request.OperatingTheatreId
                     && s.Status != SurgeryStatus.Cancelled
                     && s.Status != SurgeryStatus.Completed
                     && startUtc < s.ScheduledEndUtc
                     && endUtc > s.ScheduledStartUtc,
                ct);

            if (conflict)
                throw new ConflictException("Operating theatre already has an overlapping surgery scheduled for the requested window.", "OT_SLOT_CONFLICT");

            var dateScope = _dateTime.UtcNow.ToString("yyyyMMdd");
            var surgeryNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "OT_SURGERY_NO", $"{hospital.Code}-OT-{dateScope}", dateScope, padWidth: 5, ct);

            var surgery = new SurgerySchedule
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                OperatingTheatreId = request.OperatingTheatreId,
                PatientId = request.PatientId,
                AdmissionId = request.AdmissionId,
                LeadSurgeonDoctorId = request.LeadSurgeonDoctorId,
                AnesthetistDoctorId = request.AnesthetistDoctorId,
                SurgeryNumber = surgeryNo,
                ProcedureName = request.ProcedureName.Trim(),
                ScheduledStartUtc = startUtc,
                ScheduledEndUtc = endUtc,
                Priority = request.Priority.Trim(),
                Status = SurgeryStatus.Scheduled,
                Notes = request.Notes?.Trim()
            };

            _dbContext.SurgerySchedules.Add(surgery);
            await _dbContext.SaveChangesAsync(ct);
            return surgery.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "OT", "SURGERY_SCHEDULED", "SurgerySchedule", id.ToString(),
            $"Scheduled surgery '{request.ProcedureName}' in OT {request.OperatingTheatreId}",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return MapSurgeryDto(await BaseSurgeryQuery().FirstAsync(s => s.Id == id, cancellationToken));
    }

    public async Task<SurgeryScheduleDto> CompletePreOpChecklistAsync(
        Guid surgeryId,
        CompletePreOpChecklistRequest request,
        CancellationToken cancellationToken = default)
    {
        var s = await _dbContext.SurgerySchedules.FirstOrDefaultAsync(x => x.Id == surgeryId, cancellationToken)
            ?? throw new NotFoundException("SurgerySchedule", surgeryId);

        await _tenantScope.EnsureHospitalAccessAsync(s.HospitalId, "CompletePreOpChecklist", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(s.HospitalId, s.BranchId, "CompletePreOpChecklist", cancellationToken);

        if (s.Status is SurgeryStatus.Completed or SurgeryStatus.Cancelled)
            throw new ConflictException($"Surgery '{s.SurgeryNumber}' cannot update pre-op checklist from status {s.Status}.");

        s.PreOpChecklistCompleted = request.PreOpChecklistCompleted;
        s.ConsentSigned = request.ConsentSigned;
        s.AnesthesiaType = request.AnesthesiaType?.Trim();
        if (s.PreOpChecklistCompleted && s.ConsentSigned && s.Status == SurgeryStatus.Scheduled)
            s.Status = SurgeryStatus.PreOpChecklistDone;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapSurgeryDto(await BaseSurgeryQuery().FirstAsync(x => x.Id == surgeryId, cancellationToken));
    }

    public async Task<SurgeryScheduleDto> StartSurgeryAsync(Guid surgeryId, CancellationToken cancellationToken = default)
    {
        var s = await _dbContext.SurgerySchedules.Include(x => x.OperatingTheatre)
            .FirstOrDefaultAsync(x => x.Id == surgeryId, cancellationToken)
            ?? throw new NotFoundException("SurgerySchedule", surgeryId);

        await _tenantScope.EnsureHospitalAccessAsync(s.HospitalId, "StartSurgery", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(s.HospitalId, s.BranchId, "StartSurgery", cancellationToken);

        if (!s.PreOpChecklistCompleted || !s.ConsentSigned)
            throw new ConflictException($"Cannot start surgery '{s.SurgeryNumber}' until both pre-op safety checklist and signed surgical consent are recorded.", "PREOP_CHECKLIST_INCOMPLETE");

        if (s.Status is not SurgeryStatus.PreOpChecklistDone and not SurgeryStatus.Scheduled)
            throw new ConflictException($"Surgery '{s.SurgeryNumber}' cannot be started from status {s.Status}.");

        s.Status = SurgeryStatus.InProgress;
        s.ActualStartUtc = _dateTime.UtcNow;
        s.OperatingTheatre.Status = OperatingTheatreStatus.InUse;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OT", "SURGERY_STARTED", "SurgerySchedule", s.Id.ToString(),
            $"Started surgery {s.SurgeryNumber}",
            AuditActionStatus.Success, hospitalId: s.HospitalId, branchId: s.BranchId, cancellationToken: cancellationToken);

        return MapSurgeryDto(await BaseSurgeryQuery().FirstAsync(x => x.Id == surgeryId, cancellationToken));
    }

    public async Task<SurgeryScheduleDto> CompleteSurgeryAsync(
        Guid surgeryId,
        CompleteSurgeryRequest request,
        CancellationToken cancellationToken = default)
    {
        var s = await _dbContext.SurgerySchedules.Include(x => x.OperatingTheatre)
            .FirstOrDefaultAsync(x => x.Id == surgeryId, cancellationToken)
            ?? throw new NotFoundException("SurgerySchedule", surgeryId);

        await _tenantScope.EnsureHospitalAccessAsync(s.HospitalId, "CompleteSurgery", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(s.HospitalId, s.BranchId, "CompleteSurgery", cancellationToken);

        if (s.Status is not SurgeryStatus.InProgress and not SurgeryStatus.Recovery)
            throw new ConflictException($"Surgery '{s.SurgeryNumber}' must be InProgress or Recovery before completion (current: {s.Status}).");

        s.AnesthesiaNotes = request.AnesthesiaNotes?.Trim();
        s.OperativeFindings = request.OperativeFindings.Trim();
        s.PostOpInstructions = request.PostOpInstructions?.Trim();
        s.ActualEndUtc = _dateTime.UtcNow;
        s.Status = SurgeryStatus.Completed;
        s.OperatingTheatre.Status = OperatingTheatreStatus.Available;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OT", "SURGERY_COMPLETED", "SurgerySchedule", s.Id.ToString(),
            $"Completed surgery {s.SurgeryNumber}",
            AuditActionStatus.Success, hospitalId: s.HospitalId, branchId: s.BranchId, cancellationToken: cancellationToken);

        return MapSurgeryDto(await BaseSurgeryQuery().FirstAsync(x => x.Id == surgeryId, cancellationToken));
    }

    private IQueryable<SurgerySchedule> BaseSurgeryQuery() => _dbContext.SurgerySchedules.AsNoTracking()
        .Include(s => s.OperatingTheatre)
        .Include(s => s.Patient)
        .Include(s => s.LeadSurgeonDoctor)
        .Include(s => s.AnesthetistDoctor);

    private static SurgeryScheduleDto MapSurgeryDto(SurgerySchedule s) => new()
    {
        Id = s.Id,
        HospitalId = s.HospitalId,
        BranchId = s.BranchId,
        OperatingTheatreId = s.OperatingTheatreId,
        OperatingTheatreName = s.OperatingTheatre.Name,
        PatientId = s.PatientId,
        PatientName = s.Patient.FullName,
        AdmissionId = s.AdmissionId,
        LeadSurgeonDoctorId = s.LeadSurgeonDoctorId,
        SurgeonName = s.LeadSurgeonDoctor.FullName,
        AnesthetistDoctorId = s.AnesthetistDoctorId,
        AnesthetistName = s.AnesthetistDoctor?.FullName,
        SurgeryNumber = s.SurgeryNumber,
        ProcedureName = s.ProcedureName,
        ScheduledStartUtc = s.ScheduledStartUtc,
        ScheduledEndUtc = s.ScheduledEndUtc,
        Priority = s.Priority,
        Status = s.Status,
        PreOpChecklistCompleted = s.PreOpChecklistCompleted,
        ConsentSigned = s.ConsentSigned,
        AnesthesiaType = s.AnesthesiaType,
        OperativeFindings = s.OperativeFindings,
        PostOpInstructions = s.PostOpInstructions
    };
}
