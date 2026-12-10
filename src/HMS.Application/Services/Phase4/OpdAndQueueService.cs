using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase4;

public sealed class OpdAndQueueService : IOpdService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;
    private readonly IOpdQueueNotifier _queueNotifier;

    public OpdAndQueueService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IAuditService auditService,
        IDateTimeProvider dateTime,
        IOpdQueueNotifier queueNotifier)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _auditService = auditService;
        _dateTime = dateTime;
        _queueNotifier = queueNotifier;
    }

    public async Task<PagedResult<OpdRegistrationDto>> GetRegistrationsAsync(
        OpdRegistrationListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.OpdRegistrations
            .AsNoTracking()
            .Include(o => o.Hospital)
            .Include(o => o.Branch)
            .Include(o => o.Department)
            .Include(o => o.Doctor)
            .Include(o => o.Patient)
            .Include(o => o.Appointment)
            .Include(o => o.QueueEntry)
            .Include(o => o.Consultation)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(o => allowedHospitals.Contains(o.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(o => allowedBranches.Contains(o.BranchId));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepartments = _currentUser.AssignedDepartmentIds;
                q = q.Where(o => allowedDepartments.Contains(o.DepartmentId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListOpdRegistrations", cancellationToken);
            q = q.Where(o => o.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
            q = q.Where(o => o.BranchId == query.BranchId.Value);

        if (query.DepartmentId.HasValue)
            q = q.Where(o => o.DepartmentId == query.DepartmentId.Value);

        if (query.DoctorId.HasValue)
            q = q.Where(o => o.DoctorId == query.DoctorId.Value);

        if (query.PatientId.HasValue)
            q = q.Where(o => o.PatientId == query.PatientId.Value);

        if (query.VisitDate.HasValue)
            q = q.Where(o => o.VisitDate == query.VisitDate.Value);

        if (query.Status.HasValue)
            q = q.Where(o => o.Status == query.Status.Value);

        if (query.IsWalkIn.HasValue)
            q = q.Where(o => o.IsWalkIn == query.IsWalkIn.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(o =>
                o.OpdNumber.Contains(s) ||
                o.Patient.FullName.Contains(s) ||
                o.Patient.RegistrationNumber.Contains(s) ||
                o.Doctor.FullName.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(o => o.RegistrationDateTimeUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new OpdRegistrationDto
            {
                Id = o.Id,
                HospitalId = o.HospitalId,
                HospitalName = o.Hospital.Name,
                BranchId = o.BranchId,
                BranchName = o.Branch.Name,
                DepartmentId = o.DepartmentId,
                DepartmentName = o.Department.Name,
                DoctorId = o.DoctorId,
                DoctorCode = o.Doctor.DoctorCode,
                DoctorName = o.Doctor.FullName,
                PatientId = o.PatientId,
                PatientRegistrationNumber = o.Patient.RegistrationNumber,
                PatientName = o.Patient.FullName,
                PatientGender = o.Patient.Gender,
                PatientAgeYears = o.Patient.AgeYears,
                PatientContactNumber = o.Patient.ContactNumber,
                AppointmentId = o.AppointmentId,
                AppointmentNumber = o.Appointment != null ? o.Appointment.AppointmentNumber : null,
                OpdNumber = o.OpdNumber,
                VisitDate = o.VisitDate,
                RegistrationDateTimeUtc = o.RegistrationDateTimeUtc,
                IsWalkIn = o.IsWalkIn,
                Status = o.Status,
                ChiefComplaint = o.ChiefComplaint,
                ConsultationFee = o.ConsultationFee,
                Notes = o.Notes,
                QueueId = o.QueueEntry != null ? o.QueueEntry.Id : null,
                TokenNumber = o.QueueEntry != null ? o.QueueEntry.TokenNumber : null,
                QueueStatus = o.QueueEntry != null ? o.QueueEntry.Status : null,
                ConsultationId = o.Consultation != null ? o.Consultation.Id : null,
                ConsultationNumber = o.Consultation != null ? o.Consultation.ConsultationNumber : null,
                ConsultationStatus = o.Consultation != null ? o.Consultation.Status : null
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<OpdRegistrationDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<OpdRegistrationDto> GetRegistrationByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var reg = await _dbContext.OpdRegistrations
            .AsNoTracking()
            .Include(o => o.Hospital)
            .Include(o => o.Branch)
            .Include(o => o.Department)
            .Include(o => o.Doctor)
            .Include(o => o.Patient)
            .Include(o => o.Appointment)
            .Include(o => o.QueueEntry)
            .Include(o => o.Consultation)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException("OpdRegistration", id);

        await _tenantScope.EnsureHospitalAccessAsync(reg.HospitalId, "ViewOpdRegistration", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(reg.HospitalId, reg.BranchId, "ViewOpdRegistration", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(reg.HospitalId, reg.DepartmentId, "ViewOpdRegistration", cancellationToken);

        return new OpdRegistrationDto
        {
            Id = reg.Id,
            HospitalId = reg.HospitalId,
            HospitalName = reg.Hospital.Name,
            BranchId = reg.BranchId,
            BranchName = reg.Branch.Name,
            DepartmentId = reg.DepartmentId,
            DepartmentName = reg.Department.Name,
            DoctorId = reg.DoctorId,
            DoctorCode = reg.Doctor.DoctorCode,
            DoctorName = reg.Doctor.FullName,
            PatientId = reg.PatientId,
            PatientRegistrationNumber = reg.Patient.RegistrationNumber,
            PatientName = reg.Patient.FullName,
            PatientGender = reg.Patient.Gender,
            PatientAgeYears = reg.Patient.AgeYears,
            PatientContactNumber = reg.Patient.ContactNumber,
            AppointmentId = reg.AppointmentId,
            AppointmentNumber = reg.Appointment?.AppointmentNumber,
            OpdNumber = reg.OpdNumber,
            VisitDate = reg.VisitDate,
            RegistrationDateTimeUtc = reg.RegistrationDateTimeUtc,
            IsWalkIn = reg.IsWalkIn,
            Status = reg.Status,
            ChiefComplaint = reg.ChiefComplaint,
            ConsultationFee = reg.ConsultationFee,
            Notes = reg.Notes,
            QueueId = reg.QueueEntry?.Id,
            TokenNumber = reg.QueueEntry?.TokenNumber,
            QueueStatus = reg.QueueEntry?.Status,
            ConsultationId = reg.Consultation?.Id,
            ConsultationNumber = reg.Consultation?.ConsultationNumber,
            ConsultationStatus = reg.Consultation?.Status
        };
    }

    public async Task<OpdRegistrationDto> CreateRegistrationAsync(
        CreateOpdRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateOpdRegistration", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateOpdRegistration", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(request.HospitalId, request.DepartmentId, "CreateOpdRegistration", cancellationToken);

        var created = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            if (!hospital.IsActive)
                throw new ValidationAppException(["Cannot register OPD visit for an inactive hospital."]);

            var branch = await _dbContext.HospitalBranches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BranchId, ct)
                ?? throw new NotFoundException("Branch", request.BranchId);
            if (branch.HospitalId != request.HospitalId || !branch.IsActive)
                throw new ValidationAppException(["Selected branch is inactive or does not belong to this hospital."]);

            var department = await _dbContext.Departments.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct)
                ?? throw new NotFoundException("Department", request.DepartmentId);
            if (department.HospitalId != request.HospitalId || !department.IsActive ||
                (department.BranchId.HasValue && department.BranchId.Value != request.BranchId))
                throw new ValidationAppException(["Selected department is invalid or inactive for this hospital/branch."]);

            var doctor = await _dbContext.Doctors.AsNoTracking()
                .Include(d => d.DoctorDepartments)
                .FirstOrDefaultAsync(d => d.Id == request.DoctorId, ct)
                ?? throw new NotFoundException("Doctor", request.DoctorId);
            if (doctor.HospitalId != request.HospitalId)
                throw new ForbiddenException("Cannot register OPD visit for a doctor from another hospital.");
            if (!doctor.IsActive)
                throw new ValidationAppException(["Cannot register OPD visit for an inactive doctor."]);

            var patient = await _dbContext.Patients.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PatientId, ct)
                ?? throw new NotFoundException("Patient", request.PatientId);
            if (patient.HospitalId != request.HospitalId)
                throw new ForbiddenException("Cannot register OPD visit for a patient from another hospital.");
            if (!patient.IsActive)
                throw new ValidationAppException(["Cannot register OPD visit for an inactive patient."]);

            var nowUtc = _dateTime.UtcNow;
            var visitDate = OpdTimeHelper.GetTodayLocal(nowUtc, hospital.TimeZoneId);
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            Appointment? linkedAppointment = null;
            if (request.AppointmentId.HasValue)
            {
                linkedAppointment = await _dbContext.Appointments
                    .FirstOrDefaultAsync(a => a.Id == request.AppointmentId.Value, ct)
                    ?? throw new NotFoundException("Appointment", request.AppointmentId.Value);

                if (linkedAppointment.HospitalId != request.HospitalId ||
                    linkedAppointment.BranchId != request.BranchId ||
                    linkedAppointment.DepartmentId != request.DepartmentId ||
                    linkedAppointment.PatientId != request.PatientId ||
                    linkedAppointment.DoctorId != request.DoctorId)
                {
                    throw new ValidationAppException(["Appointment does not match the specified hospital, branch, department, doctor, and patient."]);
                }

                if (linkedAppointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.NoShow or AppointmentStatus.Completed)
                {
                    throw new ConflictException($"Cannot register OPD for an appointment in '{linkedAppointment.Status}' status.");
                }

                var appointmentAlreadyRegistered = await _dbContext.OpdRegistrations.AnyAsync(
                    o => o.AppointmentId == linkedAppointment.Id && o.Status != OpdRegistrationStatus.Cancelled, ct);

                if (appointmentAlreadyRegistered)
                {
                    throw new ConflictException("An active OPD registration already exists for this appointment.", "DUPLICATE_OPD_APPOINTMENT");
                }

                visitDate = linkedAppointment.AppointmentDate;

                if (linkedAppointment.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed)
                {
                    var oldStatus = linkedAppointment.Status;
                    linkedAppointment.Status = AppointmentStatus.Arrived;
                    _dbContext.AppointmentStatusHistories.Add(new AppointmentStatusHistory
                    {
                        AppointmentId = linkedAppointment.Id,
                        FromStatus = oldStatus,
                        ToStatus = AppointmentStatus.Arrived,
                        ChangedBy = actor,
                        ChangedAtUtc = nowUtc,
                        Remarks = "Checked in via OPD registration"
                    });
                }
            }

            var duplicateActiveOpd = await _dbContext.OpdRegistrations.AnyAsync(o =>
                o.HospitalId == request.HospitalId &&
                o.PatientId == request.PatientId &&
                o.DoctorId == request.DoctorId &&
                o.VisitDate == visitDate &&
                o.Status != OpdRegistrationStatus.Completed &&
                o.Status != OpdRegistrationStatus.Cancelled,
                ct);

            if (duplicateActiveOpd)
            {
                throw new ConflictException(
                    "Patient already has an active OPD registration with this doctor for today.",
                    "DUPLICATE_ACTIVE_OPD");
            }

            var dateScope = visitDate.ToString("yyyyMMdd");
            var opdNumber = await _sequenceService.NextFormattedNumberAsync(
                hospital.Id,
                "OPD_NO",
                $"{hospital.Code}-OPD-{dateScope}",
                dateScope,
                padWidth: 5,
                ct);

            var tokenScope = $"{request.BranchId:N}_{request.DoctorId:N}_{dateScope}";
            var tokenNumber = await _sequenceService.NextIntegerSequenceAsync(
                hospital.Id,
                "OPD_QUEUE_TOKEN",
                tokenScope,
                ct);

            var reg = new OpdRegistration
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                DepartmentId = request.DepartmentId,
                DoctorId = request.DoctorId,
                PatientId = request.PatientId,
                AppointmentId = request.AppointmentId,
                OpdNumber = opdNumber,
                VisitDate = visitDate,
                RegistrationDateTimeUtc = nowUtc,
                IsWalkIn = request.IsWalkIn || !request.AppointmentId.HasValue,
                Status = OpdRegistrationStatus.InQueue,
                ChiefComplaint = request.ChiefComplaint?.Trim() ?? linkedAppointment?.ReasonForVisit,
                ConsultationFee = doctor.ConsultationFee,
                Notes = request.Notes?.Trim()
            };

            var queueEntry = new OpdQueue
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                DepartmentId = request.DepartmentId,
                DoctorId = request.DoctorId,
                PatientId = request.PatientId,
                OpdRegistrationId = reg.Id,
                QueueDate = visitDate,
                TokenNumber = tokenNumber,
                Status = QueueStatus.Waiting,
                PriorityOrder = request.PriorityOrder,
                QueuedAtUtc = nowUtc,
                CurrentRemarks = reg.IsWalkIn ? "Walk-in OPD token issued" : "Appointment OPD token issued"
            };

            queueEntry.Histories.Add(new OpdQueueHistory
            {
                OpdQueueId = queueEntry.Id,
                FromStatus = null,
                ToStatus = QueueStatus.Waiting,
                ChangedBy = actor,
                ChangedAtUtc = nowUtc,
                Remarks = queueEntry.CurrentRemarks
            });

            _dbContext.OpdRegistrations.Add(reg);
            _dbContext.OpdQueues.Add(queueEntry);
            await _dbContext.SaveChangesAsync(ct);

            return (reg.Id, OpdNumber: opdNumber, TokenNumber: tokenNumber, VisitDate: visitDate, DoctorName: doctor.FullName, PatientName: patient.FullName);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "OPD_REGISTRATION_CREATE",
            "OpdRegistration",
            created.Id.ToString(),
            $"Registered OPD {created.OpdNumber} (Token #{created.TokenNumber}) for {created.PatientName} with Dr. {created.DoctorName}",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        await _queueNotifier.NotifyQueueChangedAsync(
            request.HospitalId, request.BranchId, request.DoctorId, created.VisitDate, "TokenIssued", cancellationToken);

        return await GetRegistrationByIdAsync(created.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<OpdQueueItemDto>> GetQueueAsync(
        OpdQueueQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.OpdQueues
            .AsNoTracking()
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .Include(x => x.Doctor)
            .Include(x => x.Patient)
            .Include(x => x.OpdRegistration)
            .ThenInclude(r => r.Consultation)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(x => allowedHospitals.Contains(x.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(x => allowedBranches.Contains(x.BranchId));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepartments = _currentUser.AssignedDepartmentIds;
                q = q.Where(x => allowedDepartments.Contains(x.DepartmentId));
            }
        }

        string? tzId = null;
        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ViewOpdQueue", cancellationToken);
            q = q.Where(x => x.HospitalId == query.HospitalId.Value);
            tzId = await _dbContext.Hospitals.AsNoTracking()
                .Where(h => h.Id == query.HospitalId.Value)
                .Select(h => h.TimeZoneId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (query.BranchId.HasValue)
            q = q.Where(x => x.BranchId == query.BranchId.Value);

        if (query.DepartmentId.HasValue)
            q = q.Where(x => x.DepartmentId == query.DepartmentId.Value);

        if (query.DoctorId.HasValue)
            q = q.Where(x => x.DoctorId == query.DoctorId.Value);

        var targetDate = query.QueueDate ?? OpdTimeHelper.GetTodayLocal(_dateTime.UtcNow, tzId);
        q = q.Where(x => x.QueueDate == targetDate);

        if (query.Status.HasValue)
            q = q.Where(x => x.Status == query.Status.Value);

        return await q
            .OrderByDescending(x => x.PriorityOrder)
            .ThenBy(x => x.TokenNumber)
            .Select(x => new OpdQueueItemDto
            {
                Id = x.Id,
                HospitalId = x.HospitalId,
                BranchId = x.BranchId,
                BranchName = x.Branch.Name,
                DepartmentId = x.DepartmentId,
                DepartmentName = x.Department.Name,
                DoctorId = x.DoctorId,
                DoctorCode = x.Doctor.DoctorCode,
                DoctorName = x.Doctor.FullName,
                PatientId = x.PatientId,
                PatientRegistrationNumber = x.Patient.RegistrationNumber,
                PatientName = x.Patient.FullName,
                PatientAgeYears = x.Patient.AgeYears,
                PatientGender = x.Patient.Gender,
                OpdRegistrationId = x.OpdRegistrationId,
                OpdNumber = x.OpdRegistration.OpdNumber,
                QueueDate = x.QueueDate,
                TokenNumber = x.TokenNumber,
                Status = x.Status,
                PriorityOrder = x.PriorityOrder,
                QueuedAtUtc = x.QueuedAtUtc,
                CalledAtUtc = x.CalledAtUtc,
                ConsultationStartedAtUtc = x.ConsultationStartedAtUtc,
                CompletedAtUtc = x.CompletedAtUtc,
                CurrentRemarks = x.CurrentRemarks,
                ConsultationId = x.OpdRegistration.Consultation != null ? x.OpdRegistration.Consultation.Id : null,
                ConsultationStatus = x.OpdRegistration.Consultation != null ? x.OpdRegistration.Consultation.Status : null
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OpdQueueHistoryDto>> GetQueueHistoryAsync(
        Guid queueId,
        CancellationToken cancellationToken = default)
    {
        var queue = await _dbContext.OpdQueues.AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == queueId, cancellationToken)
            ?? throw new NotFoundException("OpdQueue", queueId);

        await _tenantScope.EnsureHospitalAccessAsync(queue.HospitalId, "ViewOpdQueueHistory", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(queue.HospitalId, queue.BranchId, "ViewOpdQueueHistory", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(queue.HospitalId, queue.DepartmentId, "ViewOpdQueueHistory", cancellationToken);

        return await _dbContext.OpdQueueHistories.AsNoTracking()
            .Where(h => h.OpdQueueId == queueId)
            .OrderBy(h => h.ChangedAtUtc)
            .Select(h => new OpdQueueHistoryDto
            {
                Id = h.Id,
                FromStatus = h.FromStatus,
                ToStatus = h.ToStatus,
                ChangedBy = h.ChangedBy,
                ChangedAtUtc = h.ChangedAtUtc,
                Remarks = h.Remarks
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<OpdQueueItemDto?> CallNextPatientAsync(
        CallNextQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CallNextQueuePatient", cancellationToken);
        if (request.BranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId.Value, "CallNextQueuePatient", cancellationToken);
        if (request.DepartmentId.HasValue)
            await _tenantScope.EnsureDepartmentAccessAsync(request.HospitalId, request.DepartmentId.Value, "CallNextQueuePatient", cancellationToken);

        var called = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var tzId = await _dbContext.Hospitals.AsNoTracking()
                .Where(h => h.Id == request.HospitalId)
                .Select(h => h.TimeZoneId)
                .FirstOrDefaultAsync(ct);

            var targetDate = request.QueueDate ?? OpdTimeHelper.GetTodayLocal(_dateTime.UtcNow, tzId);

            var q = _dbContext.OpdQueues
                .Where(x => x.HospitalId == request.HospitalId &&
                            x.DoctorId == request.DoctorId &&
                            x.QueueDate == targetDate &&
                            x.Status == QueueStatus.Waiting);

            if (request.BranchId.HasValue)
                q = q.Where(x => x.BranchId == request.BranchId.Value);

            if (request.DepartmentId.HasValue)
                q = q.Where(x => x.DepartmentId == request.DepartmentId.Value);

            var next = await q
                .OrderByDescending(x => x.PriorityOrder)
                .ThenBy(x => x.TokenNumber)
                .FirstOrDefaultAsync(ct);

            if (next is null)
                return null;

            await _tenantScope.EnsureBranchAccessAsync(next.HospitalId, next.BranchId, "CallNextQueuePatient", ct);
            await _tenantScope.EnsureDepartmentAccessAsync(next.HospitalId, next.DepartmentId, "CallNextQueuePatient", ct);

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var remarks = request.Remarks?.Trim() ?? "Patient called to consultation room";

            next.Status = QueueStatus.Called;
            next.CalledAtUtc = now;
            next.CurrentRemarks = remarks;

            _dbContext.OpdQueueHistories.Add(new OpdQueueHistory
            {
                OpdQueueId = next.Id,
                FromStatus = QueueStatus.Waiting,
                ToStatus = QueueStatus.Called,
                ChangedBy = actor,
                ChangedAtUtc = now,
                Remarks = remarks
            });

            await _dbContext.SaveChangesAsync(ct);
            return new { next.Id, next.HospitalId, next.BranchId, next.DoctorId, next.QueueDate, next.TokenNumber };
        }, cancellationToken);

        if (called is null)
            return null;

        await _auditService.LogAuditAsync(
            "OPD",
            "QUEUE_CALL_NEXT",
            "OpdQueue",
            called.Id.ToString(),
            $"Called Token #{called.TokenNumber}",
            AuditActionStatus.Success,
            hospitalId: called.HospitalId,
            branchId: called.BranchId,
            cancellationToken: cancellationToken);

        await _queueNotifier.NotifyQueueChangedAsync(
            called.HospitalId, called.BranchId, called.DoctorId, called.QueueDate, "PatientCalled", cancellationToken);

        return await GetQueueItemByIdAsync(called.Id, cancellationToken);
    }

    public async Task<OpdQueueItemDto> StartConsultationFromQueueAsync(
        Guid queueId,
        QueueActionRequest? request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var entry = await _dbContext.OpdQueues
                .Include(x => x.OpdRegistration)
                .FirstOrDefaultAsync(x => x.Id == queueId, ct)
                ?? throw new NotFoundException("OpdQueue", queueId);

            await EnsureQueueScopeAsync(entry, "StartQueueConsultation", ct);

            if (entry.Status is not (QueueStatus.Waiting or QueueStatus.Called))
                throw new ConflictException($"Cannot start consultation for queue entry in '{entry.Status}' status.");

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var oldStatus = entry.Status;
            var remarks = request?.Remarks?.Trim() ?? "Consultation started";

            entry.Status = QueueStatus.InConsultation;
            entry.CalledAtUtc ??= now;
            entry.ConsultationStartedAtUtc = now;
            entry.CurrentRemarks = remarks;

            entry.OpdRegistration.Status = OpdRegistrationStatus.InConsultation;

            if (entry.OpdRegistration.AppointmentId.HasValue)
            {
                var appt = await _dbContext.Appointments
                    .FirstOrDefaultAsync(a => a.Id == entry.OpdRegistration.AppointmentId.Value, ct);
                if (appt is not null && appt.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed or AppointmentStatus.Arrived)
                {
                    var prevAppt = appt.Status;
                    appt.Status = AppointmentStatus.InProgress;
                    _dbContext.AppointmentStatusHistories.Add(new AppointmentStatusHistory
                    {
                        AppointmentId = appt.Id,
                        FromStatus = prevAppt,
                        ToStatus = AppointmentStatus.InProgress,
                        ChangedBy = actor,
                        ChangedAtUtc = now,
                        Remarks = "Consultation started from OPD queue"
                    });
                }
            }

            _dbContext.OpdQueueHistories.Add(new OpdQueueHistory
            {
                OpdQueueId = entry.Id,
                FromStatus = oldStatus,
                ToStatus = QueueStatus.InConsultation,
                ChangedBy = actor,
                ChangedAtUtc = now,
                Remarks = remarks
            });

            await _dbContext.SaveChangesAsync(ct);
            return entry;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "QUEUE_START_CONSULTATION",
            "OpdQueue",
            updated.Id.ToString(),
            $"Token #{updated.TokenNumber} moved to InConsultation",
            AuditActionStatus.Success,
            hospitalId: updated.HospitalId,
            branchId: updated.BranchId,
            cancellationToken: cancellationToken);

        await _queueNotifier.NotifyQueueChangedAsync(
            updated.HospitalId, updated.BranchId, updated.DoctorId, updated.QueueDate, "ConsultationStarted", cancellationToken);

        return await GetQueueItemByIdAsync(updated.Id, cancellationToken);
    }

    public Task<OpdQueueItemDto> SkipQueueEntryAsync(Guid queueId, QueueActionRequest? request, CancellationToken cancellationToken = default)
        => TransitionQueueAsync(
            queueId,
            QueueStatus.Skipped,
            [QueueStatus.Waiting, QueueStatus.Called],
            "QUEUE_SKIP",
            request?.Remarks ?? "Patient temporarily skipped",
            updateRegistrationToCancelled: false,
            cancellationToken);

    public Task<OpdQueueItemDto> RequeueSkippedEntryAsync(Guid queueId, QueueActionRequest? request, CancellationToken cancellationToken = default)
        => TransitionQueueAsync(
            queueId,
            QueueStatus.Waiting,
            [QueueStatus.Skipped],
            "QUEUE_REQUEUE",
            request?.Remarks ?? "Skipped patient requeued",
            updateRegistrationToCancelled: false,
            cancellationToken);

    public Task<OpdQueueItemDto> CancelQueueEntryAsync(Guid queueId, QueueActionRequest? request, CancellationToken cancellationToken = default)
        => TransitionQueueAsync(
            queueId,
            QueueStatus.Cancelled,
            [QueueStatus.Waiting, QueueStatus.Called, QueueStatus.Skipped],
            "QUEUE_CANCEL",
            request?.Remarks ?? "Queue token cancelled",
            updateRegistrationToCancelled: true,
            cancellationToken);

    private async Task<OpdQueueItemDto> TransitionQueueAsync(
        Guid queueId,
        QueueStatus targetStatus,
        QueueStatus[] allowedStatuses,
        string auditAction,
        string remarks,
        bool updateRegistrationToCancelled,
        CancellationToken cancellationToken)
    {
        var updated = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var entry = await _dbContext.OpdQueues
                .Include(x => x.OpdRegistration)
                .FirstOrDefaultAsync(x => x.Id == queueId, ct)
                ?? throw new NotFoundException("OpdQueue", queueId);

            await EnsureQueueScopeAsync(entry, auditAction, ct);

            if (!allowedStatuses.Contains(entry.Status))
                throw new ConflictException($"Invalid queue status transition from '{entry.Status}' to '{targetStatus}'.");

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var oldStatus = entry.Status;

            entry.Status = targetStatus;
            entry.CurrentRemarks = remarks.Trim();

            if (updateRegistrationToCancelled)
            {
                entry.OpdRegistration.Status = OpdRegistrationStatus.Cancelled;
            }

            _dbContext.OpdQueueHistories.Add(new OpdQueueHistory
            {
                OpdQueueId = entry.Id,
                FromStatus = oldStatus,
                ToStatus = targetStatus,
                ChangedBy = actor,
                ChangedAtUtc = now,
                Remarks = entry.CurrentRemarks
            });

            await _dbContext.SaveChangesAsync(ct);
            return entry;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            auditAction,
            "OpdQueue",
            updated.Id.ToString(),
            $"Token #{updated.TokenNumber} changed to {targetStatus}",
            AuditActionStatus.Success,
            hospitalId: updated.HospitalId,
            branchId: updated.BranchId,
            cancellationToken: cancellationToken);

        await _queueNotifier.NotifyQueueChangedAsync(
            updated.HospitalId, updated.BranchId, updated.DoctorId, updated.QueueDate, targetStatus.ToString(), cancellationToken);

        return await GetQueueItemByIdAsync(updated.Id, cancellationToken);
    }

    private async Task EnsureQueueScopeAsync(OpdQueue entry, string operation, CancellationToken ct)
    {
        await _tenantScope.EnsureHospitalAccessAsync(entry.HospitalId, operation, ct);
        await _tenantScope.EnsureBranchAccessAsync(entry.HospitalId, entry.BranchId, operation, ct);
        await _tenantScope.EnsureDepartmentAccessAsync(entry.HospitalId, entry.DepartmentId, operation, ct);
    }

    private async Task<OpdQueueItemDto> GetQueueItemByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.OpdQueues.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new OpdQueueItemDto
            {
                Id = x.Id,
                HospitalId = x.HospitalId,
                BranchId = x.BranchId,
                BranchName = x.Branch.Name,
                DepartmentId = x.DepartmentId,
                DepartmentName = x.Department.Name,
                DoctorId = x.DoctorId,
                DoctorCode = x.Doctor.DoctorCode,
                DoctorName = x.Doctor.FullName,
                PatientId = x.PatientId,
                PatientRegistrationNumber = x.Patient.RegistrationNumber,
                PatientName = x.Patient.FullName,
                PatientAgeYears = x.Patient.AgeYears,
                PatientGender = x.Patient.Gender,
                OpdRegistrationId = x.OpdRegistrationId,
                OpdNumber = x.OpdRegistration.OpdNumber,
                QueueDate = x.QueueDate,
                TokenNumber = x.TokenNumber,
                Status = x.Status,
                PriorityOrder = x.PriorityOrder,
                QueuedAtUtc = x.QueuedAtUtc,
                CalledAtUtc = x.CalledAtUtc,
                ConsultationStartedAtUtc = x.ConsultationStartedAtUtc,
                CompletedAtUtc = x.CompletedAtUtc,
                CurrentRemarks = x.CurrentRemarks,
                ConsultationId = x.OpdRegistration.Consultation != null ? x.OpdRegistration.Consultation.Id : null,
                ConsultationStatus = x.OpdRegistration.Consultation != null ? x.OpdRegistration.Consultation.Status : null
            })
            .FirstAsync(cancellationToken);
    }
}
