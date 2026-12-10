using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase4;

public sealed class DoctorAvailabilityService : IDoctorAvailabilityService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly IAuditService _auditService;

    public DoctorAvailabilityService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<DoctorAvailabilityDto>> GetAvailabilitiesAsync(
        DoctorAvailabilityQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.DoctorAvailabilities
            .AsNoTracking()
            .Include(a => a.Hospital)
            .Include(a => a.Branch)
            .Include(a => a.Doctor)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(a => allowedHospitals.Contains(a.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(a => allowedBranches.Contains(a.BranchId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListDoctorAvailability", cancellationToken);
            q = q.Where(a => a.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
        {
            var branch = await _dbContext.HospitalBranches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == query.BranchId.Value, cancellationToken);
            if (branch is not null)
            {
                await _tenantScope.EnsureBranchAccessAsync(branch.HospitalId, branch.Id, "ListDoctorAvailability", cancellationToken);
            }

            q = q.Where(a => a.BranchId == query.BranchId.Value);
        }

        if (query.DoctorId.HasValue)
            q = q.Where(a => a.DoctorId == query.DoctorId.Value);

        if (query.DayOfWeek.HasValue)
            q = q.Where(a => a.DayOfWeek == query.DayOfWeek.Value);

        if (query.IsActive.HasValue)
            q = q.Where(a => a.IsActive == query.IsActive.Value);

        return await q
            .OrderBy(a => a.Doctor.FullName)
            .ThenBy(a => a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .Select(a => new DoctorAvailabilityDto
            {
                Id = a.Id,
                HospitalId = a.HospitalId,
                HospitalName = a.Hospital.Name,
                HospitalTimeZoneId = a.Hospital.TimeZoneId,
                BranchId = a.BranchId,
                BranchName = a.Branch.Name,
                DoctorId = a.DoctorId,
                DoctorCode = a.Doctor.DoctorCode,
                DoctorName = a.Doctor.FullName,
                DayOfWeek = a.DayOfWeek,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                BreakStartTime = a.BreakStartTime,
                BreakEndTime = a.BreakEndTime,
                SlotDurationMinutes = a.SlotDurationMinutes,
                IsActive = a.IsActive,
                CreatedAtUtc = a.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DoctorAvailabilityDto> CreateAvailabilityAsync(
        CreateDoctorAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateDoctorAvailability", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateDoctorAvailability", cancellationToken);

        var hospital = await _dbContext.Hospitals.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == request.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        if (!hospital.IsActive)
            throw new ValidationAppException(["Cannot configure doctor availability for an inactive hospital."]);

        var branch = await _dbContext.HospitalBranches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.BranchId, cancellationToken)
            ?? throw new NotFoundException("Branch", request.BranchId);

        if (branch.HospitalId != request.HospitalId || !branch.IsActive)
            throw new ValidationAppException(["The selected branch is invalid or inactive for this hospital."]);

        var doctor = await _dbContext.Doctors
            .Include(d => d.DoctorDepartments)
            .FirstOrDefaultAsync(d => d.Id == request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", request.DoctorId);

        if (doctor.HospitalId != request.HospitalId)
            throw new ForbiddenException("Cannot configure availability for a doctor from another hospital.");

        if (!doctor.IsActive)
            throw new ValidationAppException(["Cannot configure availability for an inactive doctor."]);

        var doctorAuthorizedAtBranch =
            doctor.PrimaryBranchId == request.BranchId ||
            doctor.DoctorDepartments.Any(dd => dd.BranchId == request.BranchId || dd.BranchId is null);

        if (!doctorAuthorizedAtBranch)
        {
            throw new ValidationAppException(["Doctor is not assigned to the specified branch."]);
        }

        var hasOverlap = await _dbContext.DoctorAvailabilities.AnyAsync(a =>
            a.DoctorId == request.DoctorId &&
            a.DayOfWeek == request.DayOfWeek &&
            a.IsActive &&
            a.StartTime < request.EndTime &&
            a.EndTime > request.StartTime,
            cancellationToken);

        if (hasOverlap)
        {
            throw new ConflictException(
                $"Doctor already has an active overlapping availability schedule on {request.DayOfWeek}.",
                "AVAILABILITY_OVERLAP");
        }

        var entity = new DoctorAvailability
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            DoctorId = request.DoctorId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            BreakStartTime = request.BreakStartTime,
            BreakEndTime = request.BreakEndTime,
            SlotDurationMinutes = request.SlotDurationMinutes,
            IsActive = true
        };

        _dbContext.DoctorAvailabilities.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "DOCTOR_AVAILABILITY_CREATE",
            "DoctorAvailability",
            entity.Id.ToString(),
            $"Created {entity.DayOfWeek} availability {entity.StartTime}-{entity.EndTime} for doctor {doctor.FullName}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return new DoctorAvailabilityDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            HospitalName = hospital.Name,
            HospitalTimeZoneId = hospital.TimeZoneId,
            BranchId = entity.BranchId,
            BranchName = branch.Name,
            DoctorId = entity.DoctorId,
            DoctorCode = doctor.DoctorCode,
            DoctorName = doctor.FullName,
            DayOfWeek = entity.DayOfWeek,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            BreakStartTime = entity.BreakStartTime,
            BreakEndTime = entity.BreakEndTime,
            SlotDurationMinutes = entity.SlotDurationMinutes,
            IsActive = entity.IsActive,
            CreatedAtUtc = entity.CreatedAtUtc
        };
    }

    public async Task<DoctorAvailabilityDto> UpdateAvailabilityAsync(
        Guid id,
        UpdateDoctorAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.DoctorAvailabilities
            .Include(a => a.Hospital)
            .Include(a => a.Branch)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("DoctorAvailability", id);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "UpdateDoctorAvailability", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "UpdateDoctorAvailability", cancellationToken);

        if (request.IsActive)
        {
            var hasOverlap = await _dbContext.DoctorAvailabilities.AnyAsync(a =>
                a.Id != entity.Id &&
                a.DoctorId == entity.DoctorId &&
                a.DayOfWeek == entity.DayOfWeek &&
                a.IsActive &&
                a.StartTime < request.EndTime &&
                a.EndTime > request.StartTime,
                cancellationToken);

            if (hasOverlap)
            {
                throw new ConflictException(
                    $"Updating this schedule conflicts with another active availability window on {entity.DayOfWeek}.",
                    "AVAILABILITY_OVERLAP");
            }
        }

        entity.StartTime = request.StartTime;
        entity.EndTime = request.EndTime;
        entity.BreakStartTime = request.BreakStartTime;
        entity.BreakEndTime = request.BreakEndTime;
        entity.SlotDurationMinutes = request.SlotDurationMinutes;
        entity.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "DOCTOR_AVAILABILITY_UPDATE",
            "DoctorAvailability",
            entity.Id.ToString(),
            $"Updated {entity.DayOfWeek} availability for doctor {entity.Doctor.FullName}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return new DoctorAvailabilityDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            HospitalName = entity.Hospital.Name,
            HospitalTimeZoneId = entity.Hospital.TimeZoneId,
            BranchId = entity.BranchId,
            BranchName = entity.Branch.Name,
            DoctorId = entity.DoctorId,
            DoctorCode = entity.Doctor.DoctorCode,
            DoctorName = entity.Doctor.FullName,
            DayOfWeek = entity.DayOfWeek,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            BreakStartTime = entity.BreakStartTime,
            BreakEndTime = entity.BreakEndTime,
            SlotDurationMinutes = entity.SlotDurationMinutes,
            IsActive = entity.IsActive,
            CreatedAtUtc = entity.CreatedAtUtc
        };
    }

    public async Task DeleteAvailabilityAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.DoctorAvailabilities
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("DoctorAvailability", id);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "DeleteDoctorAvailability", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "DeleteDoctorAvailability", cancellationToken);

        entity.IsActive = false;
        entity.IsDeleted = true;
        entity.DeletedAtUtc = DateTime.UtcNow;
        entity.DeletedBy = _currentUser.UserName ?? _currentUser.UserId;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "DOCTOR_AVAILABILITY_DELETE",
            "DoctorAvailability",
            entity.Id.ToString(),
            $"Removed availability {entity.DayOfWeek} {entity.StartTime}-{entity.EndTime} for doctor {entity.Doctor.FullName}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<DoctorUnavailablePeriodDto>> GetUnavailablePeriodsAsync(
        Guid hospitalId,
        Guid doctorId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, "ListDoctorUnavailablePeriods", cancellationToken);

        var hospital = await _dbContext.Hospitals.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", hospitalId);

        var q = _dbContext.DoctorUnavailablePeriods
            .AsNoTracking()
            .Include(p => p.Branch)
            .Include(p => p.Doctor)
            .Where(p => p.HospitalId == hospitalId && p.DoctorId == doctorId && p.IsActive);

        if (_currentUser.AssignedBranchIds.Count > 0 && !_currentUser.IsSuperAdmin)
        {
            var allowedBranches = _currentUser.AssignedBranchIds;
            q = q.Where(p => !p.BranchId.HasValue || allowedBranches.Contains(p.BranchId.Value));
        }

        if (fromDate.HasValue)
        {
            var fromUtc = OpdTimeHelper.LocalToUtc(fromDate.Value, TimeOnly.MinValue, hospital.TimeZoneId);
            q = q.Where(p => p.EndDateTimeUtc >= fromUtc);
        }

        if (toDate.HasValue)
        {
            var toUtc = OpdTimeHelper.LocalToUtc(toDate.Value, new TimeOnly(23, 59, 59), hospital.TimeZoneId);
            q = q.Where(p => p.StartDateTimeUtc <= toUtc);
        }

        var items = await q.OrderBy(p => p.StartDateTimeUtc).ToListAsync(cancellationToken);
        return items.Select(p => MapUnavailableDto(p, hospital.TimeZoneId)).ToList();
    }

    public async Task<DoctorUnavailablePeriodDto> CreateUnavailablePeriodAsync(
        CreateDoctorUnavailablePeriodRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateDoctorUnavailablePeriod", cancellationToken);
        if (request.BranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId.Value, "CreateDoctorUnavailablePeriod", cancellationToken);

        var hospital = await _dbContext.Hospitals.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == request.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        string? branchName = null;
        if (request.BranchId.HasValue)
        {
            var branch = await _dbContext.HospitalBranches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken)
                ?? throw new NotFoundException("Branch", request.BranchId.Value);
            if (branch.HospitalId != request.HospitalId)
                throw new ValidationAppException(["Branch does not belong to the specified hospital."]);
            branchName = branch.Name;
        }

        var doctor = await _dbContext.Doctors.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", request.DoctorId);

        if (doctor.HospitalId != request.HospitalId)
            throw new ForbiddenException("Cannot configure unavailability for a doctor from another hospital.");

        var startUtc = OpdTimeHelper.LocalToUtc(request.StartDateTimeLocal, hospital.TimeZoneId);
        var endUtc = OpdTimeHelper.LocalToUtc(request.EndDateTimeLocal, hospital.TimeZoneId);

        if (endUtc <= startUtc)
            throw new ValidationAppException(["Unavailable end date/time must be strictly after start date/time."]);

        var overlaps = await _dbContext.DoctorUnavailablePeriods.AnyAsync(p =>
            p.HospitalId == request.HospitalId &&
            p.DoctorId == request.DoctorId &&
            p.IsActive &&
            (p.BranchId == null || request.BranchId == null || p.BranchId == request.BranchId) &&
            p.StartDateTimeUtc < endUtc &&
            p.EndDateTimeUtc > startUtc,
            cancellationToken);

        if (overlaps)
        {
            throw new ConflictException("An active unavailable or leave period already overlaps this time range.", "UNAVAILABLE_PERIOD_OVERLAP");
        }

        var entity = new DoctorUnavailablePeriod
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            DoctorId = request.DoctorId,
            StartDateTimeUtc = startUtc,
            EndDateTimeUtc = endUtc,
            PeriodType = request.PeriodType,
            Reason = request.Reason.Trim(),
            IsActive = true
        };

        _dbContext.DoctorUnavailablePeriods.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "DOCTOR_UNAVAILABLE_CREATE",
            "DoctorUnavailablePeriod",
            entity.Id.ToString(),
            $"Recorded {entity.PeriodType} period for doctor {doctor.FullName} ({request.StartDateTimeLocal:g} - {request.EndDateTimeLocal:g})",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return new DoctorUnavailablePeriodDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            BranchId = entity.BranchId,
            BranchName = branchName,
            DoctorId = entity.DoctorId,
            DoctorName = doctor.FullName,
            HospitalTimeZoneId = hospital.TimeZoneId,
            StartDateTimeUtc = entity.StartDateTimeUtc,
            EndDateTimeUtc = entity.EndDateTimeUtc,
            StartDateTimeLocal = OpdTimeHelper.UtcToLocal(entity.StartDateTimeUtc, hospital.TimeZoneId),
            EndDateTimeLocal = OpdTimeHelper.UtcToLocal(entity.EndDateTimeUtc, hospital.TimeZoneId),
            PeriodType = entity.PeriodType,
            Reason = entity.Reason,
            IsActive = entity.IsActive
        };
    }

    public async Task DeleteUnavailablePeriodAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.DoctorUnavailablePeriods
            .Include(p => p.Doctor)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("DoctorUnavailablePeriod", id);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "DeleteDoctorUnavailablePeriod", cancellationToken);
        if (entity.BranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId.Value, "DeleteDoctorUnavailablePeriod", cancellationToken);

        entity.IsActive = false;
        entity.IsDeleted = true;
        entity.DeletedAtUtc = DateTime.UtcNow;
        entity.DeletedBy = _currentUser.UserName ?? _currentUser.UserId;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "DOCTOR_UNAVAILABLE_DELETE",
            "DoctorUnavailablePeriod",
            entity.Id.ToString(),
            $"Removed unavailable period for doctor {entity.Doctor.FullName}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<DoctorSlotDto>> GetAvailableSlotsAsync(
        AvailableSlotsQuery query,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId, "ViewDoctorSlots", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(query.HospitalId, query.BranchId, "ViewDoctorSlots", cancellationToken);

        var hospital = await _dbContext.Hospitals.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == query.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", query.HospitalId);

        var doctor = await _dbContext.Doctors.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == query.DoctorId && d.HospitalId == query.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Doctor", query.DoctorId);

        if (!doctor.IsActive)
            return [];

        var schedules = await _dbContext.DoctorAvailabilities.AsNoTracking()
            .Where(a => a.HospitalId == query.HospitalId &&
                        a.BranchId == query.BranchId &&
                        a.DoctorId == query.DoctorId &&
                        a.DayOfWeek == query.Date.DayOfWeek &&
                        a.IsActive)
            .OrderBy(a => a.StartTime)
            .ToListAsync(cancellationToken);

        if (schedules.Count == 0)
            return [];

        var dayStartUtc = OpdTimeHelper.LocalToUtc(query.Date, TimeOnly.MinValue, hospital.TimeZoneId);
        var dayEndUtc = OpdTimeHelper.LocalToUtc(query.Date, new TimeOnly(23, 59, 59), hospital.TimeZoneId);

        var leaves = await _dbContext.DoctorUnavailablePeriods.AsNoTracking()
            .Where(p => p.HospitalId == query.HospitalId &&
                        p.DoctorId == query.DoctorId &&
                        p.IsActive &&
                        (p.BranchId == null || p.BranchId == query.BranchId) &&
                        p.StartDateTimeUtc <= dayEndUtc &&
                        p.EndDateTimeUtc >= dayStartUtc)
            .ToListAsync(cancellationToken);

        var bookedAppointments = await _dbContext.Appointments.AsNoTracking()
            .Where(a => a.DoctorId == query.DoctorId &&
                        a.AppointmentDate == query.Date &&
                        a.Status != AppointmentStatus.Cancelled &&
                        a.Status != AppointmentStatus.NoShow)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync(cancellationToken);

        var slots = new List<DoctorSlotDto>();
        foreach (var sched in schedules)
        {
            var duration = Math.Max(5, query.SlotDurationMinutes ?? sched.SlotDurationMinutes);
            var cursor = sched.StartTime;
            while (cursor.AddMinutes(duration) <= sched.EndTime)
            {
                var slotEnd = cursor.AddMinutes(duration);
                var slotStartUtc = OpdTimeHelper.LocalToUtc(query.Date, cursor, hospital.TimeZoneId);
                var slotEndUtc = OpdTimeHelper.LocalToUtc(query.Date, slotEnd, hospital.TimeZoneId);

                string? reason = null;
                if (sched.BreakStartTime.HasValue && sched.BreakEndTime.HasValue &&
                    cursor < sched.BreakEndTime.Value && slotEnd > sched.BreakStartTime.Value)
                {
                    reason = "Scheduled Break";
                }
                else if (leaves.Any(l => l.StartDateTimeUtc < slotEndUtc && l.EndDateTimeUtc > slotStartUtc))
                {
                    reason = "Doctor Unavailable / Leave";
                }
                else if (bookedAppointments.Any(b => b.StartTime < slotEnd && b.EndTime > cursor))
                {
                    reason = "Already Booked";
                }

                slots.Add(new DoctorSlotDto
                {
                    StartTime = cursor,
                    EndTime = slotEnd,
                    StartDateTimeUtc = slotStartUtc,
                    EndDateTimeUtc = slotEndUtc,
                    IsAvailable = reason is null,
                    UnavailableReason = reason
                });

                cursor = slotEnd;
            }
        }

        return slots;
    }

    private static DoctorUnavailablePeriodDto MapUnavailableDto(DoctorUnavailablePeriod p, string timeZoneId) => new()
    {
        Id = p.Id,
        HospitalId = p.HospitalId,
        BranchId = p.BranchId,
        BranchName = p.Branch?.Name,
        DoctorId = p.DoctorId,
        DoctorName = p.Doctor?.FullName ?? string.Empty,
        HospitalTimeZoneId = timeZoneId,
        StartDateTimeUtc = p.StartDateTimeUtc,
        EndDateTimeUtc = p.EndDateTimeUtc,
        StartDateTimeLocal = OpdTimeHelper.UtcToLocal(p.StartDateTimeUtc, timeZoneId),
        EndDateTimeLocal = OpdTimeHelper.UtcToLocal(p.EndDateTimeUtc, timeZoneId),
        PeriodType = p.PeriodType,
        Reason = p.Reason,
        IsActive = p.IsActive
    };
}
