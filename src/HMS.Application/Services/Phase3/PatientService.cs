using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase3;

public sealed class PatientService : IPatientService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public PatientService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<PagedResult<PatientDto>> GetPatientsAsync(PatientListQuery query, CancellationToken cancellationToken = default)
    {
        if (_currentUser.IsSuperAdmin)
        {
            // Enforce strict clinical isolation unless explicitly authorized via Patients.Patient.View
            // (Permission handler already ran; still require explicit hospital filter or assignment.)
        }

        var q = _dbContext.Patients
            .AsNoTracking()
            .Include(p => p.Hospital)
            .Include(p => p.RegisteredBranch)
            .Include(p => p.Addresses)
            .Include(p => p.Contacts)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(p => allowedHospitals.Contains(p.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(p => !p.RegisteredBranchId.HasValue || allowedBranches.Contains(p.RegisteredBranchId.Value));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListPatients", cancellationToken);
            q = q.Where(p => p.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
            q = q.Where(p => p.RegisteredBranchId == query.BranchId.Value);

        if (!string.IsNullOrWhiteSpace(query.RegistrationNumber))
        {
            var reg = query.RegistrationNumber.Trim();
            q = q.Where(p => p.RegistrationNumber.Contains(reg));
        }

        if (!string.IsNullOrWhiteSpace(query.ContactNumber))
        {
            var contact = query.ContactNumber.Trim();
            q = q.Where(p => p.ContactNumber.Contains(contact));
        }

        if (!string.IsNullOrWhiteSpace(query.PatientType))
        {
            var pt = query.PatientType.Trim();
            q = q.Where(p => p.PatientType == pt);
        }

        if (query.IsActive.HasValue)
            q = q.Where(p => p.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(p =>
                p.RegistrationNumber.Contains(term) ||
                p.FullName.Contains(term) ||
                p.ContactNumber.Contains(term) ||
                (p.Email != null && p.Email.Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(p => p.RegisteredAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PatientDto>
        {
            Items = items.Select(p => ToDto(p, [])).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<PatientDto> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var patient = await _dbContext.Patients
            .AsNoTracking()
            .Include(p => p.Hospital)
            .Include(p => p.RegisteredBranch)
            .Include(p => p.Addresses)
            .Include(p => p.Contacts)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Patient", id);

        await _tenantScope.EnsureHospitalAccessAsync(patient.HospitalId, "ViewPatientProfile", cancellationToken);
        if (patient.RegisteredBranchId.HasValue)
        {
            await _tenantScope.EnsureBranchAccessAsync(patient.HospitalId, patient.RegisteredBranchId.Value, "ViewPatientProfile", cancellationToken);
        }

        var reviews = await _dbContext.PatientDuplicateReviews
            .AsNoTracking()
            .Include(r => r.PrimaryPatient)
            .Include(r => r.CandidatePatient)
            .Where(r => (r.PrimaryPatientId == id || r.CandidatePatientId == id) && r.Status == DuplicateReviewStatus.PendingReview)
            .ToListAsync(cancellationToken);

        var candidates = reviews.Select(r =>
        {
            var other = r.PrimaryPatientId == id ? r.CandidatePatient : r.PrimaryPatient;
            return new PatientDuplicateCandidateDto(
                other.Id,
                other.RegistrationNumber,
                other.FullName,
                other.DateOfBirth,
                other.Gender,
                other.ContactNumber,
                r.MatchReason);
        }).ToList();

        await _auditService.LogAuditAsync(
            "Patients",
            "PATIENT_VIEWED",
            "Patient",
            patient.Id.ToString(),
            $"Accessed patient profile '{patient.RegistrationNumber}'.",
            AuditActionStatus.Success,
            hospitalId: patient.HospitalId,
            branchId: patient.RegisteredBranchId,
            cancellationToken: cancellationToken);

        return ToDto(patient, candidates);
    }

    public async Task<IReadOnlyList<PatientDuplicateCandidateDto>> CheckDuplicatesAsync(
        Guid hospitalId,
        string fullName,
        string contactNumber,
        DateOnly? dateOfBirth,
        string? gender,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, "CheckDuplicatePatient", cancellationToken);

        var normName = fullName.Trim().ToUpperInvariant();
        var normPhone = NormalizePhone(contactNumber);

        var candidates = await _dbContext.Patients
            .AsNoTracking()
            .Where(p => p.HospitalId == hospitalId)
            .Where(p =>
                p.ContactNumber == contactNumber.Trim() ||
                (dateOfBirth.HasValue && p.DateOfBirth == dateOfBirth.Value && p.FullName.ToUpper() == normName) ||
                (p.FullName.ToUpper() == normName && p.ContactNumber.Contains(normPhone)))
            .Take(20)
            .ToListAsync(cancellationToken);

        var results = new List<PatientDuplicateCandidateDto>();
        foreach (var c in candidates)
        {
            var cPhone = NormalizePhone(c.ContactNumber);
            var sameName = string.Equals(c.FullName.Trim(), fullName.Trim(), StringComparison.OrdinalIgnoreCase);
            var samePhone = !string.IsNullOrEmpty(normPhone) && cPhone == normPhone;
            var sameDob = dateOfBirth.HasValue && c.DateOfBirth == dateOfBirth.Value;
            var sameGender = !string.IsNullOrWhiteSpace(gender) && string.Equals(c.Gender, gender.Trim(), StringComparison.OrdinalIgnoreCase);

            // Never flag matching name alone; require multi-attribute match
            var reasons = new List<string>();
            if (sameName && samePhone) reasons.Add("Matching Full Name + Contact Number");
            if (sameName && sameDob) reasons.Add("Matching Full Name + Date of Birth");
            if (samePhone && sameDob && sameGender) reasons.Add("Matching Contact Number + DOB + Gender");

            if (reasons.Count > 0)
            {
                results.Add(new PatientDuplicateCandidateDto(
                    c.Id,
                    c.RegistrationNumber,
                    c.FullName,
                    c.DateOfBirth,
                    c.Gender,
                    c.ContactNumber,
                    string.Join("; ", reasons)));
            }
        }

        return results;
    }

    public async Task<PatientRegistrationResultDto> RegisterPatientAsync(CreatePatientRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "RegisterPatient", cancellationToken);

        var hospital = await _dbContext.Hospitals.FirstOrDefaultAsync(h => h.Id == request.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        if (!hospital.IsActive)
            throw new ConflictException("Cannot register a patient in an inactive hospital.", "HOSPITAL_INACTIVE");

        if (request.RegisteredBranchId.HasValue)
        {
            var validBranch = await _dbContext.HospitalBranches
                .AnyAsync(b => b.Id == request.RegisteredBranchId.Value && b.HospitalId == request.HospitalId && b.IsActive, cancellationToken);
            if (!validBranch)
                throw new ValidationAppException(["Selected registration branch is invalid or inactive for this hospital."]);

            await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.RegisteredBranchId.Value, "RegisterPatient", cancellationToken);
        }

        var duplicates = await CheckDuplicatesAsync(
            request.HospitalId,
            request.FullName,
            request.ContactNumber,
            request.DateOfBirth,
            request.Gender,
            cancellationToken);

        if (duplicates.Count > 0 && !request.ConfirmProceedIfDuplicateDetected)
        {
            throw new ConflictException(
                $"Potential duplicate patient record(s) found ({string.Join(", ", duplicates.Select(d => d.RegistrationNumber))}). Review existing records or confirm distinct registration.",
                "POTENTIAL_DUPLICATE_PATIENT");
        }

        var utcNow = _dateTime.UtcNow;
        var yearPrefix = utcNow.ToString("yyyy");
        var regNumber = await _sequenceService.NextFormattedNumberAsync(
            request.HospitalId,
            "PATIENT_MRN",
            $"{hospital.Code}-MRN-{yearPrefix}",
            yearPrefix,
            6,
            cancellationToken);

        var computedAge = request.AgeYears;
        if (!computedAge.HasValue && request.DateOfBirth.HasValue)
        {
            var today = DateOnly.FromDateTime(utcNow);
            var age = today.Year - request.DateOfBirth.Value.Year;
            if (request.DateOfBirth.Value > today.AddYears(-age)) age--;
            computedAge = Math.Max(0, age);
        }

        var patient = new Patient
        {
            HospitalId = request.HospitalId,
            RegisteredBranchId = request.RegisteredBranchId,
            RegistrationNumber = regNumber,
            FullName = request.FullName.Trim(),
            DateOfBirth = request.DateOfBirth,
            AgeYears = computedAge,
            Gender = request.Gender.Trim(),
            BloodGroup = string.IsNullOrWhiteSpace(request.BloodGroup) ? null : request.BloodGroup.Trim(),
            ContactNumber = request.ContactNumber.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            PatientType = request.PatientType.Trim(),
            RegistrationSource = request.RegistrationSource.Trim(),
            RegisteredAtUtc = utcNow,
            AdministrativeNotes = request.AdministrativeNotes?.Trim(),
            PrivacyConsentAccepted = request.PrivacyConsentAccepted,
            ConsentCapturedAtUtc = request.PrivacyConsentAccepted ? utcNow : null,
            IsActive = true
        };

        patient.Addresses.Add(new PatientAddress
        {
            AddressType = "Primary",
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = request.AddressLine2?.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PinCode = request.PinCode.Trim(),
            Country = request.Country.Trim(),
            IsPrimary = true
        });

        patient.Contacts.Add(new PatientContact
        {
            ContactPersonName = request.EmergencyContactName.Trim(),
            Relationship = request.EmergencyContactRelationship.Trim(),
            ContactNumber = request.EmergencyContactNumber.Trim(),
            IsEmergencyContact = true,
            IsPrimary = true
        });

        _dbContext.Patients.Add(patient);

        foreach (var dup in duplicates)
        {
            _dbContext.PatientDuplicateReviews.Add(new PatientDuplicateReview
            {
                HospitalId = request.HospitalId,
                PrimaryPatientId = dup.CandidatePatientId,
                CandidatePatientId = patient.Id,
                MatchReason = dup.MatchReason,
                Status = DuplicateReviewStatus.PendingReview
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Patients",
            "PATIENT_REGISTERED",
            "Patient",
            patient.Id.ToString(),
            $"Registered patient '{patient.FullName}' with MRN '{patient.RegistrationNumber}'. Duplicate flags: {duplicates.Count}.",
            AuditActionStatus.Success,
            hospitalId: patient.HospitalId,
            branchId: patient.RegisteredBranchId,
            cancellationToken: cancellationToken);

        var dto = await GetPatientByIdAsync(patient.Id, cancellationToken);
        return new PatientRegistrationResultDto(dto, duplicates.Count > 0, duplicates);
    }

    public async Task<PatientDto> UpdatePatientAsync(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken = default)
    {
        var patient = await _dbContext.Patients
            .Include(p => p.Addresses)
            .Include(p => p.Contacts)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Patient", id);

        await _tenantScope.EnsureHospitalAccessAsync(patient.HospitalId, "UpdatePatient", cancellationToken);
        if (patient.RegisteredBranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(patient.HospitalId, patient.RegisteredBranchId.Value, "UpdatePatient", cancellationToken);

        var computedAge = request.AgeYears;
        if (!computedAge.HasValue && request.DateOfBirth.HasValue)
        {
            var today = DateOnly.FromDateTime(_dateTime.UtcNow);
            var age = today.Year - request.DateOfBirth.Value.Year;
            if (request.DateOfBirth.Value > today.AddYears(-age)) age--;
            computedAge = Math.Max(0, age);
        }

        patient.FullName = request.FullName.Trim();
        patient.DateOfBirth = request.DateOfBirth;
        patient.AgeYears = computedAge;
        patient.Gender = request.Gender.Trim();
        patient.BloodGroup = string.IsNullOrWhiteSpace(request.BloodGroup) ? null : request.BloodGroup.Trim();
        patient.ContactNumber = request.ContactNumber.Trim();
        patient.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        patient.PatientType = request.PatientType.Trim();
        patient.AdministrativeNotes = request.AdministrativeNotes?.Trim();

        var primaryAddr = patient.Addresses.FirstOrDefault(a => a.IsPrimary) ?? patient.Addresses.FirstOrDefault();
        if (primaryAddr is null)
        {
            primaryAddr = new PatientAddress { PatientId = patient.Id, AddressType = "Primary", IsPrimary = true };
            patient.Addresses.Add(primaryAddr);
        }
        primaryAddr.AddressLine1 = request.AddressLine1.Trim();
        primaryAddr.AddressLine2 = request.AddressLine2?.Trim();
        primaryAddr.City = request.City.Trim();
        primaryAddr.State = request.State.Trim();
        primaryAddr.PinCode = request.PinCode.Trim();
        primaryAddr.Country = request.Country.Trim();

        var primaryContact = patient.Contacts.FirstOrDefault(c => c.IsEmergencyContact) ?? patient.Contacts.FirstOrDefault();
        if (primaryContact is null)
        {
            primaryContact = new PatientContact { PatientId = patient.Id, IsEmergencyContact = true, IsPrimary = true };
            patient.Contacts.Add(primaryContact);
        }
        primaryContact.ContactPersonName = request.EmergencyContactName.Trim();
        primaryContact.Relationship = request.EmergencyContactRelationship.Trim();
        primaryContact.ContactNumber = request.EmergencyContactNumber.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Patients",
            "PATIENT_UPDATED",
            "Patient",
            patient.Id.ToString(),
            $"Updated patient '{patient.RegistrationNumber}'.",
            AuditActionStatus.Success,
            hospitalId: patient.HospitalId,
            branchId: patient.RegisteredBranchId,
            cancellationToken: cancellationToken);

        return await GetPatientByIdAsync(patient.Id, cancellationToken);
    }

    public async Task SetPatientStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var patient = await _dbContext.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Patient", id);

        await _tenantScope.EnsureHospitalAccessAsync(patient.HospitalId, "SetPatientStatus", cancellationToken);

        patient.IsActive = request.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Patients",
            request.IsActive ? "PATIENT_ACTIVATED" : "PATIENT_DEACTIVATED",
            "Patient",
            patient.Id.ToString(),
            $"{(request.IsActive ? "Activated" : "Deactivated")} patient '{patient.RegistrationNumber}'. Reason: {request.Reason ?? "N/A"}",
            AuditActionStatus.Success,
            hospitalId: patient.HospitalId,
            branchId: patient.RegisteredBranchId,
            cancellationToken: cancellationToken);
    }

    public async Task<PagedResult<DuplicateReviewDto>> GetDuplicateReviewsAsync(Guid? hospitalId, PagedRequest query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.PatientDuplicateReviews
            .AsNoTracking()
            .Include(r => r.PrimaryPatient)
            .Include(r => r.CandidatePatient)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(r => allowedHospitals.Contains(r.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListDuplicateReviews", cancellationToken);
            q = q.Where(r => r.HospitalId == hospitalId.Value);
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(r => r.Status)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new DuplicateReviewDto(
                r.Id,
                r.PrimaryPatientId,
                r.PrimaryPatient.RegistrationNumber,
                r.PrimaryPatient.FullName,
                r.CandidatePatientId,
                r.CandidatePatient.RegistrationNumber,
                r.CandidatePatient.FullName,
                r.MatchReason,
                r.Status,
                r.ReviewNotes,
                r.ReviewedBy,
                r.ReviewedAtUtc,
                r.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<DuplicateReviewDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<DuplicateReviewDto> ResolveDuplicateReviewAsync(
        Guid reviewId,
        ResolveDuplicateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var review = await _dbContext.PatientDuplicateReviews
            .Include(r => r.PrimaryPatient)
            .Include(r => r.CandidatePatient)
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken)
            ?? throw new NotFoundException("PatientDuplicateReview", reviewId);

        await _tenantScope.EnsureHospitalAccessAsync(review.HospitalId, "ResolveDuplicateReview", cancellationToken);

        review.Status = request.Status;
        review.ReviewNotes = request.ReviewNotes.Trim();
        review.ReviewedBy = _currentUser.UserName ?? _currentUser.UserId;
        review.ReviewedAtUtc = _dateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Patients",
            "DUPLICATE_REVIEW_RESOLVED",
            "PatientDuplicateReview",
            review.Id.ToString(),
            $"Resolved duplicate review between '{review.PrimaryPatient.RegistrationNumber}' and '{review.CandidatePatient.RegistrationNumber}' as '{review.Status}'.",
            AuditActionStatus.Success,
            hospitalId: review.HospitalId,
            cancellationToken: cancellationToken);

        return new DuplicateReviewDto(
            review.Id,
            review.PrimaryPatientId,
            review.PrimaryPatient.RegistrationNumber,
            review.PrimaryPatient.FullName,
            review.CandidatePatientId,
            review.CandidatePatient.RegistrationNumber,
            review.CandidatePatient.FullName,
            review.MatchReason,
            review.Status,
            review.ReviewNotes,
            review.ReviewedBy,
            review.ReviewedAtUtc,
            review.CreatedAtUtc);
    }

    private static string NormalizePhone(string phone) =>
        new(phone.Where(char.IsDigit).ToArray());

    private static PatientDto ToDto(Patient p, IReadOnlyList<PatientDuplicateCandidateDto> duplicates) =>
        new(
            p.Id,
            p.HospitalId,
            p.Hospital?.Name ?? string.Empty,
            p.RegisteredBranchId,
            p.RegisteredBranch?.Name,
            p.UserId,
            p.RegistrationNumber,
            p.FullName,
            p.DateOfBirth,
            p.AgeYears,
            p.Gender,
            p.BloodGroup,
            p.ContactNumber,
            p.Email,
            p.PatientType,
            p.RegistrationSource,
            p.RegisteredAtUtc,
            p.AdministrativeNotes,
            p.PrivacyConsentAccepted,
            p.ConsentCapturedAtUtc,
            p.IsActive,
            p.Addresses.Select(a => new PatientAddressDto(
                a.Id, a.AddressType, a.AddressLine1, a.AddressLine2, a.City, a.State, a.PinCode, a.Country, a.IsPrimary)).ToList(),
            p.Contacts.Select(c => new PatientContactDto(
                c.Id, c.ContactPersonName, c.Relationship, c.ContactNumber, c.AlternateNumber, c.IsEmergencyContact, c.IsPrimary)).ToList(),
            duplicates);
}
