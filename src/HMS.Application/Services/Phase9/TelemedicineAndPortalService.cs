using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Operations;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase9;

public sealed class DefaultTelemedicineProviderAdapter : ITelemedicineProviderAdapter
{
    public string ProviderName => "HMS-WebRTC-Bridge";

    public (string JoinUrl, string RoomToken) ProvisionMeetingRoom(string sessionNumber, DateTime scheduledStartUtc)
    {
        var token = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        return ($"https://telemed.hms.local/rooms/{sessionNumber}?token={token}", token);
    }
}

public sealed class TelemedicineAndPortalService : ITelemedicineAndPortalService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly ITelemedicineProviderAdapter _videoAdapter;
    private readonly IDateTimeProvider _dateTime;

    public TelemedicineAndPortalService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IAuditService auditService,
        ITelemedicineProviderAdapter videoAdapter,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _auditService = auditService;
        _videoAdapter = videoAdapter;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<TelemedicineSessionDto>> GetSessionsAsync(Guid? hospitalId, Guid? doctorId, CancellationToken cancellationToken = default)
    {
        var q = BaseSessionQuery();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(s => allowed.Contains(s.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListTelemedicineSessions", cancellationToken);
            q = q.Where(s => s.HospitalId == hospitalId.Value);
        }
        if (doctorId.HasValue) q = q.Where(s => s.DoctorId == doctorId.Value);

        var rows = await q.OrderByDescending(s => s.ScheduledStartUtc).ToListAsync(cancellationToken);
        return rows.Select(MapSessionDto).ToList();
    }

    public async Task<TelemedicineSessionDto> ScheduleSessionAsync(ScheduleTelemedicineSessionRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "ScheduleTelemedicineSession", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "ScheduleTelemedicineSession", cancellationToken);

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var patientOk = await _dbContext.Patients.AnyAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct);
            if (!patientOk) throw new ValidationAppException(["Patient not found or inactive."]);

            var docOk = await _dbContext.Doctors.AnyAsync(d => d.Id == request.DoctorId && d.HospitalId == request.HospitalId && d.IsActive, ct);
            if (!docOk) throw new ValidationAppException(["Doctor not found or inactive."]);

            var dateScope = _dateTime.UtcNow.ToString("yyyyMMdd");
            var sessionNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "TEL_SESSION_NO", $"{hospital.Code}-TEL-{dateScope}", dateScope, padWidth: 5, ct);

            var (joinUrl, _) = _videoAdapter.ProvisionMeetingRoom(sessionNo, request.ScheduledStartUtc.ToUniversalTime());

            var session = new TelemedicineSession
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                AppointmentId = request.AppointmentId,
                PatientId = request.PatientId,
                DoctorId = request.DoctorId,
                SessionNumber = sessionNo,
                ScheduledStartUtc = request.ScheduledStartUtc.ToUniversalTime(),
                Status = TelemedicineSessionStatus.Scheduled,
                VideoProvider = _videoAdapter.ProviderName,
                MeetingJoinUrl = joinUrl,
                PatientConsentRecorded = request.PatientConsentRecorded
            };

            _dbContext.TelemedicineSessions.Add(session);
            await _dbContext.SaveChangesAsync(ct);
            return session.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "TELEMEDICINE", "TELEMEDICINE_SESSION_SCHEDULED", "TelemedicineSession", id.ToString(),
            $"Scheduled telemedicine consultation session for patient {request.PatientId}",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return MapSessionDto(await BaseSessionQuery().FirstAsync(s => s.Id == id, cancellationToken));
    }

    public async Task<TelemedicineSessionDto> StartSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.TelemedicineSessions.FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken)
            ?? throw new NotFoundException("TelemedicineSession", sessionId);

        await _tenantScope.EnsureHospitalAccessAsync(session.HospitalId, "StartTelemedicineSession", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(session.HospitalId, session.BranchId, "StartTelemedicineSession", cancellationToken);

        if (!session.PatientConsentRecorded)
            throw new ConflictException("Telemedicine consent from the patient must be recorded before starting the video consultation.", "TELEMEDICINE_CONSENT_REQUIRED");

        session.Status = TelemedicineSessionStatus.InSession;
        session.StartedAtUtc = _dateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapSessionDto(await BaseSessionQuery().FirstAsync(s => s.Id == sessionId, cancellationToken));
    }

    public async Task<TelemedicineSessionDto> CompleteSessionAsync(Guid sessionId, CompleteTelemedicineSessionRequest request, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.TelemedicineSessions.FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken)
            ?? throw new NotFoundException("TelemedicineSession", sessionId);

        await _tenantScope.EnsureHospitalAccessAsync(session.HospitalId, "CompleteTelemedicineSession", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(session.HospitalId, session.BranchId, "CompleteTelemedicineSession", cancellationToken);

        if (session.Status != TelemedicineSessionStatus.InSession)
            throw new ConflictException($"Telemedicine session '{session.SessionNumber}' must be InSession before completion.");

        session.ClinicalNotes = request.ClinicalNotes.Trim();
        session.Status = TelemedicineSessionStatus.Completed;
        session.EndedAtUtc = _dateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "TELEMEDICINE", "TELEMEDICINE_SESSION_COMPLETED", "TelemedicineSession", session.Id.ToString(),
            $"Completed telemedicine session {session.SessionNumber}",
            AuditActionStatus.Success, hospitalId: session.HospitalId, branchId: session.BranchId, cancellationToken: cancellationToken);

        return MapSessionDto(await BaseSessionQuery().FirstAsync(s => s.Id == sessionId, cancellationToken));
    }

    public async Task<PatientPortalSummaryDto> GetOwnPortalSummaryAsync(CancellationToken cancellationToken = default)
    {
        var patient = await ResolveAuthenticatedPatientAsync(cancellationToken);

        var appts = await _dbContext.Appointments.AsNoTracking()
            .Include(a => a.Hospital).Include(a => a.Branch).Include(a => a.Department).Include(a => a.Doctor)
            .Where(a => a.PatientId == patient.Id)
            .OrderByDescending(a => a.AppointmentDate)
            .Take(25)
            .Select(a => new AppointmentDto
            {
                Id = a.Id,
                HospitalId = a.HospitalId,
                HospitalName = a.Hospital.Name,
                BranchId = a.BranchId,
                BranchName = a.Branch.Name,
                DepartmentId = a.DepartmentId,
                DepartmentName = a.Department.Name,
                DoctorId = a.DoctorId,
                DoctorCode = a.Doctor.DoctorCode,
                DoctorName = a.Doctor.FullName,
                Specialization = a.Doctor.Specialization,
                PatientId = a.PatientId,
                PatientRegistrationNumber = patient.RegistrationNumber,
                PatientName = patient.FullName,
                AppointmentNumber = a.AppointmentNumber,
                AppointmentDate = a.AppointmentDate,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                Status = a.Status
            }).ToListAsync(cancellationToken);

        var prescriptions = await _dbContext.Prescriptions.AsNoTracking()
            .Include(p => p.Hospital).Include(p => p.Branch).Include(p => p.Department).Include(p => p.Doctor).Include(p => p.Items)
            .Where(p => p.PatientId == patient.Id)
            .OrderByDescending(p => p.PrescribedAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        var labs = await _dbContext.LabOrders.AsNoTracking()
            .Include(l => l.Hospital).Include(l => l.Branch).Include(l => l.Department).Include(l => l.Doctor).Include(l => l.Items)
            .Where(l => l.PatientId == patient.Id)
            .OrderByDescending(l => l.OrderedAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        var rads = await _dbContext.RadiologyOrders.AsNoTracking()
            .Include(r => r.Hospital).Include(r => r.Branch).Include(r => r.Department).Include(r => r.Doctor).Include(r => r.Report)
            .Where(r => r.PatientId == patient.Id)
            .OrderByDescending(r => r.OrderedAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        var invoices = await _dbContext.Invoices.AsNoTracking()
            .Include(i => i.Branch).Include(i => i.Items).Include(i => i.Payments)
            .Where(i => i.PatientId == patient.Id && i.Status != InvoiceStatus.Draft)
            .OrderByDescending(i => i.InvoiceDateUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        var sessions = await BaseSessionQuery()
            .Where(s => s.PatientId == patient.Id)
            .OrderByDescending(s => s.ScheduledStartUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        var feedbacks = await _dbContext.PatientFeedbacks.AsNoTracking()
            .Where(f => f.PatientId == patient.Id)
            .OrderByDescending(f => f.SubmittedAtUtc)
            .Take(20)
            .Select(f => new PatientFeedbackDto
            {
                Id = f.Id,
                Rating = f.Rating,
                Category = f.Category,
                Comments = f.Comments,
                SubmittedAtUtc = f.SubmittedAtUtc
            }).ToListAsync(cancellationToken);

        return new PatientPortalSummaryDto
        {
            PatientId = patient.Id,
            HospitalId = patient.HospitalId,
            RegistrationNumber = patient.RegistrationNumber,
            FullName = patient.FullName,
            BloodGroup = patient.BloodGroup ?? "Unknown",
            ContactNumber = patient.ContactNumber,
            Appointments = appts,
            Prescriptions = prescriptions.Select(p => new PrescriptionDto
            {
                Id = p.Id,
                HospitalId = p.HospitalId,
                HospitalName = p.Hospital.Name,
                BranchId = p.BranchId,
                BranchName = p.Branch.Name,
                DepartmentId = p.DepartmentId,
                DepartmentName = p.Department.Name,
                PatientId = p.PatientId,
                PatientRegistrationNumber = patient.RegistrationNumber,
                PatientName = patient.FullName,
                DoctorId = p.DoctorId,
                DoctorName = p.Doctor.FullName,
                PrescriptionNumber = p.PrescriptionNumber,
                PrescribedAtUtc = p.PrescribedAtUtc,
                Status = p.Status,
                Items = p.Items.Select(i => new PrescriptionItemDto
                {
                    Id = i.Id,
                    MedicineName = i.MedicineName,
                    Dosage = i.Dosage,
                    Frequency = i.Frequency,
                    DurationDays = i.DurationDays,
                    Quantity = i.Quantity,
                    DispensedQuantity = i.DispensedQuantity
                }).ToList()
            }).ToList(),
            LabOrders = labs.Select(l => new LabOrderDto
            {
                Id = l.Id,
                HospitalId = l.HospitalId,
                HospitalName = l.Hospital.Name,
                BranchId = l.BranchId,
                BranchName = l.Branch.Name,
                DepartmentId = l.DepartmentId,
                DepartmentName = l.Department.Name,
                PatientId = l.PatientId,
                PatientRegistrationNumber = patient.RegistrationNumber,
                PatientName = patient.FullName,
                DoctorId = l.DoctorId,
                DoctorName = l.Doctor.FullName,
                OrderNumber = l.OrderNumber,
                Priority = l.Priority,
                Status = l.Status,
                OrderedAtUtc = l.OrderedAtUtc,
                Items = l.Items.Where(i => i.IsApproved).Select(i => new LabOrderItemDto
                {
                    Id = i.Id,
                    TestCode = i.TestCode,
                    TestName = i.TestName,
                    ResultValue = i.ResultValue,
                    Unit = i.Unit,
                    AbnormalFlag = i.AbnormalFlag,
                    IsApproved = i.IsApproved,
                    ApprovedAtUtc = i.ApprovedAtUtc
                }).ToList()
            }).ToList(),
            RadiologyOrders = rads.Select(r => new RadiologyOrderDto
            {
                Id = r.Id,
                HospitalId = r.HospitalId,
                HospitalName = r.Hospital.Name,
                BranchId = r.BranchId,
                BranchName = r.Branch.Name,
                DepartmentId = r.DepartmentId,
                DepartmentName = r.Department.Name,
                PatientId = r.PatientId,
                PatientRegistrationNumber = patient.RegistrationNumber,
                PatientName = patient.FullName,
                DoctorId = r.DoctorId,
                DoctorName = r.Doctor.FullName,
                OrderNumber = r.OrderNumber,
                AccessionNumber = r.AccessionNumber,
                Modality = r.Modality,
                ProcedureName = r.ProcedureName,
                Status = r.Status,
                OrderedAtUtc = r.OrderedAtUtc,
                Report = r.Report != null && r.Report.Status == RadiologyReportStatus.Approved
                    ? new RadiologyReportDto
                    {
                        Id = r.Report.Id,
                        ReportNumber = r.Report.ReportNumber,
                        Findings = r.Report.Findings,
                        Impression = r.Report.Impression,
                        Status = r.Report.Status,
                        ApprovedAtUtc = r.Report.ApprovedAtUtc
                    }
                    : null
            }).ToList(),
            Invoices = invoices.Select(i => new InvoiceDto
            {
                Id = i.Id,
                HospitalId = i.HospitalId,
                BranchId = i.BranchId,
                BranchName = i.Branch.Name,
                InvoiceNumber = i.InvoiceNumber,
                Category = i.Category,
                PatientId = i.PatientId,
                PatientName = patient.FullName,
                PatientRegistrationNumber = patient.RegistrationNumber,
                Status = i.Status,
                InvoiceDateUtc = i.InvoiceDateUtc,
                TotalAmount = i.TotalAmount,
                PaidAmount = i.PaidAmount,
                BalanceDue = i.BalanceDue
            }).ToList(),
            TelemedicineSessions = sessions.Select(MapSessionDto).ToList(),
            Feedbacks = feedbacks
        };
    }

    public async Task<PatientFeedbackDto> SubmitOwnFeedbackAsync(SubmitPatientFeedbackRequest request, CancellationToken cancellationToken = default)
    {
        var patient = await ResolveAuthenticatedPatientAsync(cancellationToken);

        var fb = new PatientFeedback
        {
            HospitalId = patient.HospitalId,
            PatientId = patient.Id,
            Rating = request.Rating,
            Category = request.Category.Trim(),
            Comments = request.Comments.Trim(),
            SubmittedAtUtc = _dateTime.UtcNow
        };

        _dbContext.PatientFeedbacks.Add(fb);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new PatientFeedbackDto
        {
            Id = fb.Id,
            Rating = fb.Rating,
            Category = fb.Category,
            Comments = fb.Comments,
            SubmittedAtUtc = fb.SubmittedAtUtc
        };
    }

    public async Task<TelemedicineSessionDto> RecordOwnSessionConsentAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var patient = await ResolveAuthenticatedPatientAsync(cancellationToken);

        var session = await _dbContext.TelemedicineSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken)
            ?? throw new NotFoundException("TelemedicineSession", sessionId);

        if (session.PatientId != patient.Id)
            throw new ForbiddenException("Patient portal users may only consent to their own telemedicine sessions.");

        session.PatientConsentRecorded = true;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "TELEMEDICINE", "TELEMEDICINE_PATIENT_CONSENTED", "TelemedicineSession", session.Id.ToString(),
            $"Patient {patient.RegistrationNumber} recorded consent for session {session.SessionNumber}",
            AuditActionStatus.Success, hospitalId: session.HospitalId, branchId: session.BranchId, cancellationToken: cancellationToken);

        return MapSessionDto(await BaseSessionQuery().FirstAsync(s => s.Id == sessionId, cancellationToken));
    }

    private async Task<Domain.Entities.Patients.Patient> ResolveAuthenticatedPatientAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.UserGuidId.HasValue)
            throw new UnauthorizedAppException();

        var patient = await _dbContext.Patients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == _currentUser.UserGuidId.Value && p.IsActive, cancellationToken);

        return patient ?? throw new ForbiddenException("No active patient record is linked to your portal login.");
    }

    private IQueryable<TelemedicineSession> BaseSessionQuery() => _dbContext.TelemedicineSessions.AsNoTracking()
        .Include(s => s.Patient)
        .Include(s => s.Doctor);

    private static TelemedicineSessionDto MapSessionDto(TelemedicineSession s) => new()
    {
        Id = s.Id,
        HospitalId = s.HospitalId,
        BranchId = s.BranchId,
        SessionNumber = s.SessionNumber,
        PatientId = s.PatientId,
        PatientName = s.Patient.FullName,
        DoctorId = s.DoctorId,
        DoctorName = s.Doctor.FullName,
        ScheduledStartUtc = s.ScheduledStartUtc,
        Status = s.Status,
        VideoProvider = s.VideoProvider,
        MeetingJoinUrl = s.MeetingJoinUrl,
        PatientConsentRecorded = s.PatientConsentRecorded,
        ClinicalNotes = s.ClinicalNotes
    };
}
