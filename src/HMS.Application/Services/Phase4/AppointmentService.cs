using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase4;

public sealed class AppointmentService : IAppointmentService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public AppointmentService(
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

    public async Task<PagedResult<AppointmentDto>> GetAppointmentsAsync(
        AppointmentListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Appointments
            .AsNoTracking()
            .Include(a => a.Hospital)
            .Include(a => a.Branch)
            .Include(a => a.Department)
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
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

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepartments = _currentUser.AssignedDepartmentIds;
                q = q.Where(a => allowedDepartments.Contains(a.DepartmentId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListAppointments", cancellationToken);
            q = q.Where(a => a.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
            q = q.Where(a => a.BranchId == query.BranchId.Value);

        if (query.DepartmentId.HasValue)
            q = q.Where(a => a.DepartmentId == query.DepartmentId.Value);

        if (query.DoctorId.HasValue)
            q = q.Where(a => a.DoctorId == query.DoctorId.Value);

        if (query.PatientId.HasValue)
            q = q.Where(a => a.PatientId == query.PatientId.Value);

        if (query.FromDate.HasValue)
            q = q.Where(a => a.AppointmentDate >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(a => a.AppointmentDate <= query.ToDate.Value);

        if (query.Status.HasValue)
            q = q.Where(a => a.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.AppointmentType))
        {
            var type = query.AppointmentType.Trim();
            q = q.Where(a => a.AppointmentType == type);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(a =>
                a.AppointmentNumber.Contains(s) ||
                a.Patient.FullName.Contains(s) ||
                a.Patient.RegistrationNumber.Contains(s) ||
                a.Doctor.FullName.Contains(s) ||
                a.Department.Name.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AppointmentDto
            {
                Id = a.Id,
                HospitalId = a.HospitalId,
                HospitalName = a.Hospital.Name,
                HospitalTimeZoneId = a.Hospital.TimeZoneId,
                BranchId = a.BranchId,
                BranchName = a.Branch.Name,
                DepartmentId = a.DepartmentId,
                DepartmentName = a.Department.Name,
                DoctorId = a.DoctorId,
                DoctorCode = a.Doctor.DoctorCode,
                DoctorName = a.Doctor.FullName,
                Specialization = a.Doctor.Specialization,
                PatientId = a.PatientId,
                PatientRegistrationNumber = a.Patient.RegistrationNumber,
                PatientName = a.Patient.FullName,
                PatientContactNumber = a.Patient.ContactNumber,
                AppointmentNumber = a.AppointmentNumber,
                AppointmentDate = a.AppointmentDate,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                StartDateTimeUtc = a.StartDateTimeUtc,
                EndDateTimeUtc = a.EndDateTimeUtc,
                AppointmentType = a.AppointmentType,
                ConsultationType = a.ConsultationType,
                BookingSource = a.BookingSource,
                Status = a.Status,
                ReasonForVisit = a.ReasonForVisit,
                Notes = a.Notes,
                CancellationReason = a.CancellationReason,
                RescheduledFromAppointmentId = a.RescheduledFromAppointmentId,
                CreatedBy = a.CreatedBy,
                CreatedAtUtc = a.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AppointmentDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<AppointmentDetailDto> GetAppointmentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var appt = await _dbContext.Appointments
            .AsNoTracking()
            .Include(a => a.Hospital)
            .Include(a => a.Branch)
            .Include(a => a.Department)
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
            .Include(a => a.StatusHistories.OrderBy(h => h.ChangedAtUtc))
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Appointment", id);

        await EnsureAppointmentScopeAsync(appt.HospitalId, appt.BranchId, appt.DepartmentId, "ViewAppointment", cancellationToken);

        var opdReg = await _dbContext.OpdRegistrations.AsNoTracking()
            .Where(o => o.AppointmentId == appt.Id && o.Status != OpdRegistrationStatus.Cancelled)
            .Select(o => new { o.Id, o.OpdNumber })
            .FirstOrDefaultAsync(cancellationToken);

        return new AppointmentDetailDto
        {
            Appointment = MapDto(appt),
            StatusHistories = appt.StatusHistories.Select(h => new AppointmentStatusHistoryDto
            {
                Id = h.Id,
                FromStatus = h.FromStatus,
                ToStatus = h.ToStatus,
                ChangedBy = h.ChangedBy,
                ChangedAtUtc = h.ChangedAtUtc,
                Remarks = h.Remarks
            }).ToList(),
            OpdRegistrationId = opdReg?.Id,
            OpdNumber = opdReg?.OpdNumber
        };
    }

    public async Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateAppointment", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateAppointment", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(request.HospitalId, request.DepartmentId, "CreateAppointment", cancellationToken);

        var createdId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var (hospital, _, _, doctor, _, startUtc, endUtc) = await ValidateAndResolveSlotAsync(
                request.HospitalId,
                request.BranchId,
                request.DepartmentId,
                request.DoctorId,
                request.PatientId,
                request.AppointmentDate,
                request.StartTime,
                request.EndTime,
                excludeAppointmentId: null,
                ct);

            var dateScope = request.AppointmentDate.ToString("yyyyMMdd");
            var number = await _sequenceService.NextFormattedNumberAsync(
                hospital.Id,
                "APPOINTMENT_NO",
                $"{hospital.Code}-APT-{dateScope}",
                dateScope,
                padWidth: 5,
                ct);

            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var appt = new Appointment
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                DepartmentId = request.DepartmentId,
                DoctorId = request.DoctorId,
                PatientId = request.PatientId,
                AppointmentNumber = number,
                AppointmentDate = request.AppointmentDate,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                StartDateTimeUtc = startUtc,
                EndDateTimeUtc = endUtc,
                AppointmentType = request.AppointmentType.Trim(),
                ConsultationType = request.ConsultationType.Trim(),
                BookingSource = request.BookingSource.Trim(),
                Status = AppointmentStatus.Scheduled,
                ReasonForVisit = request.ReasonForVisit?.Trim(),
                Notes = request.Notes?.Trim()
            };

            appt.StatusHistories.Add(new AppointmentStatusHistory
            {
                AppointmentId = appt.Id,
                FromStatus = null,
                ToStatus = AppointmentStatus.Scheduled,
                ChangedBy = actor,
                ChangedAtUtc = _dateTime.UtcNow,
                Remarks = "Appointment booked"
            });

            _dbContext.Appointments.Add(appt);
            await _dbContext.SaveChangesAsync(ct);

            return (appt.Id, number, doctor.FullName);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "APPOINTMENTS",
            "APPOINTMENT_CREATE",
            "Appointment",
            createdId.Id.ToString(),
            $"Booked appointment {createdId.number} with Dr. {createdId.FullName} on {request.AppointmentDate:yyyy-MM-dd} {request.StartTime:HH:mm}-{request.EndTime:HH:mm}",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        return (await GetAppointmentByIdAsync(createdId.Id, cancellationToken)).Appointment;
    }

    public async Task<AppointmentDto> UpdateAppointmentAsync(
        Guid id,
        UpdateAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appt = await _dbContext.Appointments
            .Include(a => a.Hospital)
            .Include(a => a.Branch)
            .Include(a => a.Department)
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Appointment", id);

        await EnsureAppointmentScopeAsync(appt.HospitalId, appt.BranchId, appt.DepartmentId, "UpdateAppointment", cancellationToken);

        if (appt.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
        {
            throw new ConflictException($"Cannot edit an appointment in '{appt.Status}' status.");
        }

        appt.AppointmentType = request.AppointmentType.Trim();
        appt.ConsultationType = request.ConsultationType.Trim();
        appt.ReasonForVisit = request.ReasonForVisit?.Trim();
        appt.Notes = request.Notes?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "APPOINTMENTS",
            "APPOINTMENT_UPDATE",
            "Appointment",
            appt.Id.ToString(),
            $"Updated appointment details for {appt.AppointmentNumber}",
            AuditActionStatus.Success,
            hospitalId: appt.HospitalId,
            branchId: appt.BranchId,
            cancellationToken: cancellationToken);

        return MapDto(appt);
    }

    public Task<AppointmentDto> ConfirmAppointmentAsync(Guid id, AppointmentActionRequest? request, CancellationToken cancellationToken = default)
        => TransitionStatusAsync(
            id,
            AppointmentStatus.Confirmed,
            [AppointmentStatus.Scheduled],
            "APPOINTMENT_CONFIRM",
            request?.Remarks ?? "Appointment confirmed",
            cancellationToken);

    public Task<AppointmentDto> MarkArrivedAsync(Guid id, AppointmentActionRequest? request, CancellationToken cancellationToken = default)
        => TransitionStatusAsync(
            id,
            AppointmentStatus.Arrived,
            [AppointmentStatus.Scheduled, AppointmentStatus.Confirmed],
            "APPOINTMENT_ARRIVED",
            request?.Remarks ?? "Patient arrived at reception",
            cancellationToken);

    public Task<AppointmentDto> MarkNoShowAsync(Guid id, AppointmentActionRequest? request, CancellationToken cancellationToken = default)
        => TransitionStatusAsync(
            id,
            AppointmentStatus.NoShow,
            [AppointmentStatus.Scheduled, AppointmentStatus.Confirmed, AppointmentStatus.Arrived],
            "APPOINTMENT_NOSHOW",
            request?.Remarks ?? "Patient marked as No-Show",
            cancellationToken);

    public async Task<AppointmentDto> CancelAppointmentAsync(
        Guid id,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appt = await _dbContext.Appointments
            .Include(a => a.Hospital)
            .Include(a => a.Branch)
            .Include(a => a.Department)
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Appointment", id);

        await EnsureAppointmentScopeAsync(appt.HospitalId, appt.BranchId, appt.DepartmentId, "CancelAppointment", cancellationToken);

        if (appt.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
        {
            throw new ConflictException($"Cannot cancel an appointment in '{appt.Status}' status.");
        }

        var oldStatus = appt.Status;
        appt.Status = AppointmentStatus.Cancelled;
        appt.CancellationReason = request.CancellationReason.Trim();

        _dbContext.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            AppointmentId = appt.Id,
            FromStatus = oldStatus,
            ToStatus = AppointmentStatus.Cancelled,
            ChangedBy = _currentUser.UserName ?? _currentUser.UserId ?? "system",
            ChangedAtUtc = _dateTime.UtcNow,
            Remarks = appt.CancellationReason
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "APPOINTMENTS",
            "APPOINTMENT_CANCEL",
            "Appointment",
            appt.Id.ToString(),
            $"Cancelled appointment {appt.AppointmentNumber}: {appt.CancellationReason}",
            AuditActionStatus.Success,
            hospitalId: appt.HospitalId,
            branchId: appt.BranchId,
            cancellationToken: cancellationToken);

        return MapDto(appt);
    }

    public async Task<AppointmentDto> RescheduleAppointmentAsync(
        Guid id,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingPreview = await _dbContext.Appointments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Appointment", id);

        var targetBranchId = request.BranchId ?? existingPreview.BranchId;
        var targetDepartmentId = request.DepartmentId ?? existingPreview.DepartmentId;

        await EnsureAppointmentScopeAsync(existingPreview.HospitalId, existingPreview.BranchId, existingPreview.DepartmentId, "RescheduleAppointment", cancellationToken);
        await EnsureAppointmentScopeAsync(existingPreview.HospitalId, targetBranchId, targetDepartmentId, "RescheduleAppointment", cancellationToken);

        var result = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var oldAppt = await _dbContext.Appointments
                .FirstOrDefaultAsync(a => a.Id == id, ct)
                ?? throw new NotFoundException("Appointment", id);

            if (oldAppt.Status is not (AppointmentStatus.Scheduled or AppointmentStatus.Confirmed))
            {
                throw new ConflictException($"Only Scheduled or Confirmed appointments can be rescheduled (current status: {oldAppt.Status}).");
            }

            var branchId = request.BranchId ?? oldAppt.BranchId;
            var departmentId = request.DepartmentId ?? oldAppt.DepartmentId;

            var (hospital, _, _, _, _, startUtc, endUtc) = await ValidateAndResolveSlotAsync(
                oldAppt.HospitalId,
                branchId,
                departmentId,
                oldAppt.DoctorId,
                oldAppt.PatientId,
                request.NewAppointmentDate,
                request.NewStartTime,
                request.NewEndTime,
                excludeAppointmentId: oldAppt.Id,
                ct);

            var dateScope = request.NewAppointmentDate.ToString("yyyyMMdd");
            var newNumber = await _sequenceService.NextFormattedNumberAsync(
                hospital.Id,
                "APPOINTMENT_NO",
                $"{hospital.Code}-APT-{dateScope}",
                dateScope,
                padWidth: 5,
                ct);

            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var now = _dateTime.UtcNow;

            var previousStatus = oldAppt.Status;
            oldAppt.Status = AppointmentStatus.Cancelled;
            oldAppt.CancellationReason = $"Rescheduled to {newNumber}: {request.Reason.Trim()}";

            _dbContext.AppointmentStatusHistories.Add(new AppointmentStatusHistory
            {
                AppointmentId = oldAppt.Id,
                FromStatus = previousStatus,
                ToStatus = AppointmentStatus.Cancelled,
                ChangedBy = actor,
                ChangedAtUtc = now,
                Remarks = oldAppt.CancellationReason
            });

            var newAppt = new Appointment
            {
                HospitalId = oldAppt.HospitalId,
                BranchId = branchId,
                DepartmentId = departmentId,
                DoctorId = oldAppt.DoctorId,
                PatientId = oldAppt.PatientId,
                AppointmentNumber = newNumber,
                AppointmentDate = request.NewAppointmentDate,
                StartTime = request.NewStartTime,
                EndTime = request.NewEndTime,
                StartDateTimeUtc = startUtc,
                EndDateTimeUtc = endUtc,
                AppointmentType = oldAppt.AppointmentType,
                ConsultationType = oldAppt.ConsultationType,
                BookingSource = oldAppt.BookingSource,
                Status = AppointmentStatus.Scheduled,
                ReasonForVisit = oldAppt.ReasonForVisit,
                Notes = request.Notes?.Trim() ?? oldAppt.Notes,
                RescheduledFromAppointmentId = oldAppt.Id
            };

            newAppt.StatusHistories.Add(new AppointmentStatusHistory
            {
                AppointmentId = newAppt.Id,
                FromStatus = null,
                ToStatus = AppointmentStatus.Scheduled,
                ChangedBy = actor,
                ChangedAtUtc = now,
                Remarks = $"Rescheduled from {oldAppt.AppointmentNumber}: {request.Reason.Trim()}"
            });

            _dbContext.Appointments.Add(newAppt);
            await _dbContext.SaveChangesAsync(ct);

            return (newAppt.Id, oldAppt.AppointmentNumber, newNumber);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "APPOINTMENTS",
            "APPOINTMENT_RESCHEDULE",
            "Appointment",
            result.Id.ToString(),
            $"Rescheduled {result.AppointmentNumber} into {result.newNumber}",
            AuditActionStatus.Success,
            hospitalId: existingPreview.HospitalId,
            branchId: targetBranchId,
            cancellationToken: cancellationToken);

        return (await GetAppointmentByIdAsync(result.Id, cancellationToken)).Appointment;
    }

    private async Task<AppointmentDto> TransitionStatusAsync(
        Guid id,
        AppointmentStatus targetStatus,
        AppointmentStatus[] allowedSourceStatuses,
        string auditAction,
        string remarks,
        CancellationToken cancellationToken)
    {
        var appt = await _dbContext.Appointments
            .Include(a => a.Hospital)
            .Include(a => a.Branch)
            .Include(a => a.Department)
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Appointment", id);

        await EnsureAppointmentScopeAsync(appt.HospitalId, appt.BranchId, appt.DepartmentId, auditAction, cancellationToken);

        if (!allowedSourceStatuses.Contains(appt.Status))
        {
            throw new ConflictException($"Invalid appointment status transition from '{appt.Status}' to '{targetStatus}'.");
        }

        var oldStatus = appt.Status;
        appt.Status = targetStatus;

        _dbContext.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            AppointmentId = appt.Id,
            FromStatus = oldStatus,
            ToStatus = targetStatus,
            ChangedBy = _currentUser.UserName ?? _currentUser.UserId ?? "system",
            ChangedAtUtc = _dateTime.UtcNow,
            Remarks = remarks.Trim()
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "APPOINTMENTS",
            auditAction,
            "Appointment",
            appt.Id.ToString(),
            $"Transitioned appointment {appt.AppointmentNumber} from {oldStatus} to {targetStatus}",
            AuditActionStatus.Success,
            hospitalId: appt.HospitalId,
            branchId: appt.BranchId,
            cancellationToken: cancellationToken);

        return MapDto(appt);
    }

    private async Task EnsureAppointmentScopeAsync(
        Guid hospitalId,
        Guid branchId,
        Guid departmentId,
        string operation,
        CancellationToken cancellationToken)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, operation, cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(hospitalId, branchId, operation, cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(hospitalId, departmentId, operation, cancellationToken);
    }

    private async Task<(
        Domain.Entities.Organization.Hospital Hospital,
        Domain.Entities.Organization.HospitalBranch Branch,
        Domain.Entities.Organization.Department Department,
        Domain.Entities.Staff.Doctor Doctor,
        Domain.Entities.Patients.Patient Patient,
        DateTime StartUtc,
        DateTime EndUtc)> ValidateAndResolveSlotAsync(
        Guid hospitalId,
        Guid branchId,
        Guid departmentId,
        Guid doctorId,
        Guid patientId,
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? excludeAppointmentId,
        CancellationToken ct)
    {
        var hospital = await _dbContext.Hospitals.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hospitalId, ct)
            ?? throw new NotFoundException("Hospital", hospitalId);

        if (!hospital.IsActive)
            throw new ValidationAppException(["Appointments cannot be scheduled at an inactive hospital."]);

        var branch = await _dbContext.HospitalBranches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == branchId, ct)
            ?? throw new NotFoundException("Branch", branchId);

        if (branch.HospitalId != hospitalId || !branch.IsActive)
            throw new ValidationAppException(["Branch is inactive or does not belong to the selected hospital."]);

        var department = await _dbContext.Departments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == departmentId, ct)
            ?? throw new NotFoundException("Department", departmentId);

        if (department.HospitalId != hospitalId || !department.IsActive ||
            (department.BranchId.HasValue && department.BranchId.Value != branchId))
        {
            throw new ValidationAppException(["Department is inactive or does not belong to the selected hospital/branch."]);
        }

        var doctor = await _dbContext.Doctors.AsNoTracking()
            .Include(d => d.DoctorDepartments)
            .FirstOrDefaultAsync(d => d.Id == doctorId, ct)
            ?? throw new NotFoundException("Doctor", doctorId);

        if (doctor.HospitalId != hospitalId)
            throw new ForbiddenException("Cannot book appointments for a doctor from another hospital.");

        if (!doctor.IsActive || doctor.EmploymentStatus is StaffEmploymentStatus.Resigned or StaffEmploymentStatus.Suspended)
            throw new ValidationAppException(["Appointments cannot be booked for an inactive or non-practicing doctor."]);

        var doctorInBranch =
            doctor.PrimaryBranchId == branchId ||
            doctor.DoctorDepartments.Any(dd => dd.BranchId == branchId || dd.BranchId is null);

        if (!doctorInBranch)
            throw new ConflictException("The selected doctor is not authorized/scheduled at this hospital branch.", "DOCTOR_BRANCH_MISMATCH");

        var doctorInDepartment =
            doctor.DoctorDepartments.Any(dd => dd.DepartmentId == departmentId);

        if (!doctorInDepartment)
            throw new ConflictException("The selected doctor is not assigned to the selected department.", "DOCTOR_DEPARTMENT_MISMATCH");

        var patient = await _dbContext.Patients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == patientId, ct)
            ?? throw new NotFoundException("Patient", patientId);

        if (patient.HospitalId != hospitalId)
            throw new ForbiddenException("Cannot book an appointment using a patient from another hospital.");

        if (!patient.IsActive)
            throw new ValidationAppException(["Appointments cannot be booked for an inactive patient."]);

        var startUtc = OpdTimeHelper.LocalToUtc(date, startTime, hospital.TimeZoneId);
        var endUtc = OpdTimeHelper.LocalToUtc(date, endTime, hospital.TimeZoneId);

        var matchingAvailabilities = await _dbContext.DoctorAvailabilities.AsNoTracking()
            .Where(a => a.HospitalId == hospitalId &&
                        a.BranchId == branchId &&
                        a.DoctorId == doctorId &&
                        a.DayOfWeek == date.DayOfWeek &&
                        a.IsActive &&
                        a.StartTime <= startTime &&
                        a.EndTime >= endTime)
            .ToListAsync(ct);

        if (matchingAvailabilities.Count == 0)
        {
            throw new ConflictException(
                $"Requested slot {startTime:HH:mm}-{endTime:HH:mm} on {date:yyyy-MM-dd} is outside doctor availability at this branch.",
                "OUTSIDE_AVAILABILITY");
        }

        var hasBreakOverlap = matchingAvailabilities.Any(a =>
            a.BreakStartTime.HasValue &&
            a.BreakEndTime.HasValue &&
            startTime < a.BreakEndTime.Value &&
            endTime > a.BreakStartTime.Value);

        if (hasBreakOverlap)
        {
            throw new ConflictException("Requested slot overlaps the doctor's configured break period.", "DOCTOR_BREAK_PERIOD");
        }

        var hasLeaveOverlap = await _dbContext.DoctorUnavailablePeriods.AsNoTracking()
            .AnyAsync(p =>
                p.HospitalId == hospitalId &&
                p.DoctorId == doctorId &&
                p.IsActive &&
                (p.BranchId == null || p.BranchId == branchId) &&
                p.StartDateTimeUtc < endUtc &&
                p.EndDateTimeUtc > startUtc,
                ct);

        if (hasLeaveOverlap)
        {
            throw new ConflictException("Doctor is on approved leave or unavailable during the requested time.", "DOCTOR_ON_LEAVE");
        }

        var hasAppointmentOverlap = await _dbContext.Appointments.AsNoTracking()
            .AnyAsync(a =>
                a.Id != excludeAppointmentId &&
                a.DoctorId == doctorId &&
                a.AppointmentDate == date &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.NoShow &&
                a.StartTime < endTime &&
                a.EndTime > startTime,
                ct);

        if (hasAppointmentOverlap)
        {
            throw new ConflictException(
                "Doctor already has another active appointment overlapping this time slot.",
                "APPOINTMENT_OVERLAP");
        }

        return (hospital, branch, department, doctor, patient, startUtc, endUtc);
    }

    private static AppointmentDto MapDto(Appointment a) => new()
    {
        Id = a.Id,
        HospitalId = a.HospitalId,
        HospitalName = a.Hospital.Name,
        HospitalTimeZoneId = a.Hospital.TimeZoneId,
        BranchId = a.BranchId,
        BranchName = a.Branch.Name,
        DepartmentId = a.DepartmentId,
        DepartmentName = a.Department.Name,
        DoctorId = a.DoctorId,
        DoctorCode = a.Doctor.DoctorCode,
        DoctorName = a.Doctor.FullName,
        Specialization = a.Doctor.Specialization,
        PatientId = a.PatientId,
        PatientRegistrationNumber = a.Patient.RegistrationNumber,
        PatientName = a.Patient.FullName,
        PatientContactNumber = a.Patient.ContactNumber,
        AppointmentNumber = a.AppointmentNumber,
        AppointmentDate = a.AppointmentDate,
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        StartDateTimeUtc = a.StartDateTimeUtc,
        EndDateTimeUtc = a.EndDateTimeUtc,
        AppointmentType = a.AppointmentType,
        ConsultationType = a.ConsultationType,
        BookingSource = a.BookingSource,
        Status = a.Status,
        ReasonForVisit = a.ReasonForVisit,
        Notes = a.Notes,
        CancellationReason = a.CancellationReason,
        RescheduledFromAppointmentId = a.RescheduledFromAppointmentId,
        CreatedBy = a.CreatedBy,
        CreatedAtUtc = a.CreatedAtUtc
    };
}
