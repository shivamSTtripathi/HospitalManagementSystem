using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase4;

public sealed class ConsultationService : IConsultationService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;
    private readonly IOpdQueueNotifier _queueNotifier;

    public ConsultationService(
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

    public async Task<PagedResult<ConsultationDto>> GetConsultationsAsync(
        ConsultationListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseConsultationQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(c => allowedHospitals.Contains(c.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(c => allowedBranches.Contains(c.BranchId));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepartments = _currentUser.AssignedDepartmentIds;
                q = q.Where(c => allowedDepartments.Contains(c.DepartmentId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListConsultations", cancellationToken);
            q = q.Where(c => c.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
            q = q.Where(c => c.BranchId == query.BranchId.Value);

        if (query.DepartmentId.HasValue)
            q = q.Where(c => c.DepartmentId == query.DepartmentId.Value);

        if (query.DoctorId.HasValue)
            q = q.Where(c => c.DoctorId == query.DoctorId.Value);

        if (query.PatientId.HasValue)
            q = q.Where(c => c.PatientId == query.PatientId.Value);

        if (query.Status.HasValue)
            q = q.Where(c => c.Status == query.Status.Value);

        if (query.FromDate.HasValue)
        {
            var fromUtc = query.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            q = q.Where(c => c.ConsultationDateUtc >= fromUtc);
        }

        if (query.ToDate.HasValue)
        {
            var toUtc = query.ToDate.Value.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);
            q = q.Where(c => c.ConsultationDateUtc <= toUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(c =>
                c.ConsultationNumber.Contains(s) ||
                c.Patient.FullName.Contains(s) ||
                c.Patient.RegistrationNumber.Contains(s) ||
                c.Doctor.FullName.Contains(s) ||
                c.ChiefComplaint.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(c => c.ConsultationDateUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ConsultationDto>
        {
            Items = items.Select(MapDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<ConsultationDto> GetConsultationByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await BaseConsultationQuery()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("Consultation", id);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "ViewConsultation", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "ViewConsultation", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(entity.HospitalId, entity.DepartmentId, "ViewConsultation", cancellationToken);

        return MapDto(entity);
    }

    public async Task<IReadOnlyList<ConsultationDto>> GetPatientConsultationHistoryAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _dbContext.Patients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        await _tenantScope.EnsureHospitalAccessAsync(patient.HospitalId, "ViewPatientConsultationHistory", cancellationToken);
        if (patient.RegisteredBranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(patient.HospitalId, patient.RegisteredBranchId.Value, "ViewPatientConsultationHistory", cancellationToken);

        var q = BaseConsultationQuery()
            .Where(c => c.PatientId == patientId);

        if (!_currentUser.IsSuperAdmin && _currentUser.AssignedDepartmentIds.Count > 0)
        {
            var depts = _currentUser.AssignedDepartmentIds;
            q = q.Where(c => depts.Contains(c.DepartmentId));
        }

        var list = await q
            .OrderByDescending(c => c.ConsultationDateUtc)
            .ToListAsync(cancellationToken);

        return list.Select(MapDto).ToList();
    }

    public async Task<ConsultationDto> CreateOrOpenConsultationAsync(
        CreateConsultationRequest request,
        CancellationToken cancellationToken = default)
    {
        var regPreview = await _dbContext.OpdRegistrations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == request.OpdRegistrationId, cancellationToken)
            ?? throw new NotFoundException("OpdRegistration", request.OpdRegistrationId);

        await _tenantScope.EnsureHospitalAccessAsync(regPreview.HospitalId, "CreateConsultation", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(regPreview.HospitalId, regPreview.BranchId, "CreateConsultation", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(regPreview.HospitalId, regPreview.DepartmentId, "CreateConsultation", cancellationToken);

        var created = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var reg = await _dbContext.OpdRegistrations
                .Include(o => o.Hospital)
                .Include(o => o.QueueEntry)
                .FirstOrDefaultAsync(o => o.Id == request.OpdRegistrationId, ct)
                ?? throw new NotFoundException("OpdRegistration", request.OpdRegistrationId);

            if (reg.Status == OpdRegistrationStatus.Cancelled)
                throw new ConflictException("Cannot open a consultation for a cancelled OPD registration.");

            var exists = await _dbContext.Consultations.AnyAsync(c => c.OpdRegistrationId == reg.Id, ct);
            if (exists)
                throw new ConflictException("A consultation record already exists for this OPD registration.", "DUPLICATE_CONSULTATION");

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var dateScope = reg.VisitDate.ToString("yyyyMMdd");

            var consultationNumber = await _sequenceService.NextFormattedNumberAsync(
                reg.HospitalId,
                "CONSULTATION_NO",
                $"{reg.Hospital.Code}-CON-{dateScope}",
                dateScope,
                padWidth: 5,
                ct);

            var consultation = new Consultation
            {
                HospitalId = reg.HospitalId,
                BranchId = reg.BranchId,
                DepartmentId = reg.DepartmentId,
                DoctorId = reg.DoctorId,
                PatientId = reg.PatientId,
                OpdRegistrationId = reg.Id,
                AppointmentId = reg.AppointmentId,
                OpdQueueId = request.OpdQueueId ?? reg.QueueEntry?.Id,
                ConsultationNumber = consultationNumber,
                ConsultationDateUtc = now,
                ChiefComplaint = request.ChiefComplaint.Trim(),
                Symptoms = request.Symptoms?.Trim(),
                ClinicalObservations = request.ClinicalObservations?.Trim(),
                ExaminationNotes = request.ExaminationNotes?.Trim(),
                PreliminaryDiagnosis = request.PreliminaryDiagnosis?.Trim(),
                DoctorNotes = request.DoctorNotes?.Trim(),
                Status = ConsultationStatus.Draft
            };

            if (request.Vitals is not null)
            {
                consultation.Vitals = BuildVitals(consultation.Id, request.Vitals, now, actor);
            }

            reg.Status = OpdRegistrationStatus.InConsultation;

            OpdQueue? queueToNotify = null;
            if (reg.QueueEntry is not null && reg.QueueEntry.Status is QueueStatus.Waiting or QueueStatus.Called)
            {
                var prevQueueStatus = reg.QueueEntry.Status;
                reg.QueueEntry.Status = QueueStatus.InConsultation;
                reg.QueueEntry.CalledAtUtc ??= now;
                reg.QueueEntry.ConsultationStartedAtUtc ??= now;
                reg.QueueEntry.CurrentRemarks = "Consultation opened";

                _dbContext.OpdQueueHistories.Add(new OpdQueueHistory
                {
                    OpdQueueId = reg.QueueEntry.Id,
                    FromStatus = prevQueueStatus,
                    ToStatus = QueueStatus.InConsultation,
                    ChangedBy = actor,
                    ChangedAtUtc = now,
                    Remarks = "Consultation opened"
                });

                queueToNotify = reg.QueueEntry;
            }

            if (reg.AppointmentId.HasValue)
            {
                var appt = await _dbContext.Appointments.FirstOrDefaultAsync(a => a.Id == reg.AppointmentId.Value, ct);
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
                        Remarks = "Consultation opened"
                    });
                }
            }

            _dbContext.Consultations.Add(consultation);
            await _dbContext.SaveChangesAsync(ct);

            return (consultation.Id, consultationNumber, reg.HospitalId, reg.BranchId, reg.DoctorId, reg.VisitDate, queueToNotify is not null);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "CONSULTATION_CREATE",
            "Consultation",
            created.Id.ToString(),
            $"Opened OPD consultation {created.consultationNumber}",
            AuditActionStatus.Success,
            hospitalId: created.HospitalId,
            branchId: created.BranchId,
            cancellationToken: cancellationToken);

        if (created.Item7)
        {
            await _queueNotifier.NotifyQueueChangedAsync(
                created.HospitalId, created.BranchId, created.DoctorId, created.VisitDate, "ConsultationOpened", cancellationToken);
        }

        return await GetConsultationByIdAsync(created.Id, cancellationToken);
    }

    public async Task<ConsultationDto> UpdateConsultationAsync(
        Guid id,
        UpdateConsultationRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultation = await _dbContext.Consultations
            .Include(c => c.Vitals)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("Consultation", id);

        await _tenantScope.EnsureHospitalAccessAsync(consultation.HospitalId, "UpdateConsultation", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(consultation.HospitalId, consultation.BranchId, "UpdateConsultation", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(consultation.HospitalId, consultation.DepartmentId, "UpdateConsultation", cancellationToken);

        if (consultation.Status == ConsultationStatus.Completed)
            throw new ConflictException("Completed consultations are locked and cannot be edited.");

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        ApplyClinicalUpdates(consultation, request.ChiefComplaint, request.Symptoms, request.ClinicalObservations,
            request.ExaminationNotes, request.PreliminaryDiagnosis, request.DoctorNotes, request.Vitals, now, actor);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "CONSULTATION_UPDATE",
            "Consultation",
            consultation.Id.ToString(),
            $"Updated draft consultation {consultation.ConsultationNumber}",
            AuditActionStatus.Success,
            hospitalId: consultation.HospitalId,
            branchId: consultation.BranchId,
            cancellationToken: cancellationToken);

        return await GetConsultationByIdAsync(consultation.Id, cancellationToken);
    }

    public async Task<ConsultationDto> CompleteConsultationAsync(
        Guid id,
        CompleteConsultationRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Consultations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("Consultation", id);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "CompleteConsultation", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "CompleteConsultation", cancellationToken);
        await _tenantScope.EnsureDepartmentAccessAsync(preview.HospitalId, preview.DepartmentId, "CompleteConsultation", cancellationToken);

        var result = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var consultation = await _dbContext.Consultations
                .Include(c => c.Vitals)
                .Include(c => c.OpdRegistration)
                .ThenInclude(o => o.QueueEntry)
                .FirstOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new NotFoundException("Consultation", id);

            if (consultation.Status == ConsultationStatus.Completed)
                throw new ConflictException("Consultation is already completed.");

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            ApplyClinicalUpdates(consultation, request.ChiefComplaint, request.Symptoms, request.ClinicalObservations,
                request.ExaminationNotes, request.PreliminaryDiagnosis, request.DoctorNotes, request.Vitals, now, actor);

            consultation.Status = ConsultationStatus.Completed;
            consultation.CompletedAtUtc = now;
            consultation.CompletedBy = actor;

            consultation.OpdRegistration.Status = OpdRegistrationStatus.Completed;

            DateOnly? notifyQueueDate = null;
            var queueEntry = consultation.OpdRegistration.QueueEntry;
            if (queueEntry is not null && queueEntry.Status != QueueStatus.Cancelled && queueEntry.Status != QueueStatus.Completed)
            {
                var prevQueueStatus = queueEntry.Status;
                queueEntry.Status = QueueStatus.Completed;
                queueEntry.CompletedAtUtc = now;
                queueEntry.CurrentRemarks = "Consultation completed";

                _dbContext.OpdQueueHistories.Add(new OpdQueueHistory
                {
                    OpdQueueId = queueEntry.Id,
                    FromStatus = prevQueueStatus,
                    ToStatus = QueueStatus.Completed,
                    ChangedBy = actor,
                    ChangedAtUtc = now,
                    Remarks = "Consultation completed"
                });

                notifyQueueDate = queueEntry.QueueDate;
            }

            if (consultation.AppointmentId.HasValue)
            {
                var appt = await _dbContext.Appointments.FirstOrDefaultAsync(a => a.Id == consultation.AppointmentId.Value, ct);
                if (appt is not null && appt.Status is not (AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow))
                {
                    var prevAppt = appt.Status;
                    appt.Status = AppointmentStatus.Completed;
                    _dbContext.AppointmentStatusHistories.Add(new AppointmentStatusHistory
                    {
                        AppointmentId = appt.Id,
                        FromStatus = prevAppt,
                        ToStatus = AppointmentStatus.Completed,
                        ChangedBy = actor,
                        ChangedAtUtc = now,
                        Remarks = $"OPD consultation {consultation.ConsultationNumber} completed"
                    });
                }
            }

            await _dbContext.SaveChangesAsync(ct);
            return (consultation.Id, consultation.ConsultationNumber, consultation.HospitalId, consultation.BranchId, consultation.DoctorId, notifyQueueDate);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "OPD",
            "CONSULTATION_COMPLETE",
            "Consultation",
            result.Id.ToString(),
            $"Completed OPD consultation {result.ConsultationNumber}",
            AuditActionStatus.Success,
            hospitalId: result.HospitalId,
            branchId: result.BranchId,
            cancellationToken: cancellationToken);

        if (result.notifyQueueDate.HasValue)
        {
            await _queueNotifier.NotifyQueueChangedAsync(
                result.HospitalId, result.BranchId, result.DoctorId, result.notifyQueueDate.Value, "ConsultationCompleted", cancellationToken);
        }

        return await GetConsultationByIdAsync(result.Id, cancellationToken);
    }

    private IQueryable<Consultation> BaseConsultationQuery() => _dbContext.Consultations
        .AsNoTracking()
        .Include(c => c.Hospital)
        .Include(c => c.Branch)
        .Include(c => c.Department)
        .Include(c => c.Doctor)
        .Include(c => c.Patient)
        .Include(c => c.OpdRegistration)
        .Include(c => c.OpdQueue)
        .Include(c => c.Vitals);

    private void ApplyClinicalUpdates(
        Consultation consultation,
        string chiefComplaint,
        string? symptoms,
        string? observations,
        string? examinationNotes,
        string? preliminaryDiagnosis,
        string? doctorNotes,
        UpsertConsultationVitalsRequest? vitalsRequest,
        DateTime now,
        string actor)
    {
        consultation.ChiefComplaint = chiefComplaint.Trim();
        consultation.Symptoms = symptoms?.Trim();
        consultation.ClinicalObservations = observations?.Trim();
        consultation.ExaminationNotes = examinationNotes?.Trim();
        consultation.PreliminaryDiagnosis = preliminaryDiagnosis?.Trim();
        consultation.DoctorNotes = doctorNotes?.Trim();

        if (vitalsRequest is null)
            return;

        if (consultation.Vitals is null)
        {
            consultation.Vitals = BuildVitals(consultation.Id, vitalsRequest, now, actor);
        }
        else
        {
            consultation.Vitals.TemperatureCelsius = vitalsRequest.TemperatureCelsius;
            consultation.Vitals.SystolicBp = vitalsRequest.SystolicBp;
            consultation.Vitals.DiastolicBp = vitalsRequest.DiastolicBp;
            consultation.Vitals.PulseRate = vitalsRequest.PulseRate;
            consultation.Vitals.RespiratoryRate = vitalsRequest.RespiratoryRate;
            consultation.Vitals.SpO2Percent = vitalsRequest.SpO2Percent;
            consultation.Vitals.WeightKg = vitalsRequest.WeightKg;
            consultation.Vitals.HeightCm = vitalsRequest.HeightCm;
            consultation.Vitals.RecordedAtUtc = now;
            consultation.Vitals.RecordedBy = actor;
        }
    }

    private static ConsultationVitals BuildVitals(
        Guid consultationId,
        UpsertConsultationVitalsRequest req,
        DateTime now,
        string actor) => new()
        {
            ConsultationId = consultationId,
            TemperatureCelsius = req.TemperatureCelsius,
            SystolicBp = req.SystolicBp,
            DiastolicBp = req.DiastolicBp,
            PulseRate = req.PulseRate,
            RespiratoryRate = req.RespiratoryRate,
            SpO2Percent = req.SpO2Percent,
            WeightKg = req.WeightKg,
            HeightCm = req.HeightCm,
            RecordedAtUtc = now,
            RecordedBy = actor
        };

    private static ConsultationDto MapDto(Consultation c) => new()
    {
        Id = c.Id,
        HospitalId = c.HospitalId,
        HospitalName = c.Hospital.Name,
        BranchId = c.BranchId,
        BranchName = c.Branch.Name,
        DepartmentId = c.DepartmentId,
        DepartmentName = c.Department.Name,
        DoctorId = c.DoctorId,
        DoctorCode = c.Doctor.DoctorCode,
        DoctorName = c.Doctor.FullName,
        PatientId = c.PatientId,
        PatientRegistrationNumber = c.Patient.RegistrationNumber,
        PatientName = c.Patient.FullName,
        PatientGender = c.Patient.Gender,
        PatientAgeYears = c.Patient.AgeYears,
        PatientBloodGroup = c.Patient.BloodGroup,
        PatientContactNumber = c.Patient.ContactNumber,
        OpdRegistrationId = c.OpdRegistrationId,
        OpdNumber = c.OpdRegistration.OpdNumber,
        AppointmentId = c.AppointmentId,
        OpdQueueId = c.OpdQueueId,
        TokenNumber = c.OpdQueue?.TokenNumber,
        ConsultationNumber = c.ConsultationNumber,
        ConsultationDateUtc = c.ConsultationDateUtc,
        ChiefComplaint = c.ChiefComplaint,
        Symptoms = c.Symptoms,
        ClinicalObservations = c.ClinicalObservations,
        ExaminationNotes = c.ExaminationNotes,
        PreliminaryDiagnosis = c.PreliminaryDiagnosis,
        DoctorNotes = c.DoctorNotes,
        Status = c.Status,
        CompletedAtUtc = c.CompletedAtUtc,
        CompletedBy = c.CompletedBy,
        CreatedAtUtc = c.CreatedAtUtc,
        Vitals = c.Vitals is null
            ? null
            : new ConsultationVitalsDto
            {
                Id = c.Vitals.Id,
                TemperatureCelsius = c.Vitals.TemperatureCelsius,
                SystolicBp = c.Vitals.SystolicBp,
                DiastolicBp = c.Vitals.DiastolicBp,
                PulseRate = c.Vitals.PulseRate,
                RespiratoryRate = c.Vitals.RespiratoryRate,
                SpO2Percent = c.Vitals.SpO2Percent,
                WeightKg = c.Vitals.WeightKg,
                HeightCm = c.Vitals.HeightCm,
                RecordedAtUtc = c.Vitals.RecordedAtUtc,
                RecordedBy = c.Vitals.RecordedBy
            }
    };
}
