using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase3;

public sealed class DoctorService : IDoctorService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly IAuditService _auditService;

    public DoctorService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _auditService = auditService;
    }

    public async Task<PagedResult<DoctorDto>> GetDoctorsAsync(DoctorListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Doctors
            .AsNoTracking()
            .Include(d => d.Hospital)
            .Include(d => d.PrimaryBranch)
            .Include(d => d.DoctorDepartments).ThenInclude(dd => dd.Department)
            .Include(d => d.DoctorDepartments).ThenInclude(dd => dd.Branch)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(d => allowedHospitals.Contains(d.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(d => !d.PrimaryBranchId.HasValue || allowedBranches.Contains(d.PrimaryBranchId.Value));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepts = _currentUser.AssignedDepartmentIds;
                q = q.Where(d => d.DoctorDepartments.Any(dd => allowedDepts.Contains(dd.DepartmentId)));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListDoctors", cancellationToken);
            q = q.Where(d => d.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
        {
            q = q.Where(d => d.PrimaryBranchId == query.BranchId.Value ||
                             d.DoctorDepartments.Any(dd => dd.BranchId == query.BranchId.Value));
        }

        if (query.DepartmentId.HasValue)
        {
            q = q.Where(d => d.DoctorDepartments.Any(dd => dd.DepartmentId == query.DepartmentId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query.Specialization))
        {
            var spec = query.Specialization.Trim();
            q = q.Where(d => d.Specialization == spec);
        }

        if (query.IsActive.HasValue)
            q = q.Where(d => d.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(d =>
                d.FullName.Contains(term) ||
                d.DoctorCode.Contains(term) ||
                d.MedicalRegistrationNumber.Contains(term) ||
                d.Specialization.Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);

        var list = await q
            .OrderBy(d => d.FullName)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DoctorDto>
        {
            Items = list.Select(ToDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<DoctorDto> GetDoctorByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var doctor = await _dbContext.Doctors
            .AsNoTracking()
            .Include(d => d.Hospital)
            .Include(d => d.PrimaryBranch)
            .Include(d => d.DoctorDepartments).ThenInclude(dd => dd.Department)
            .Include(d => d.DoctorDepartments).ThenInclude(dd => dd.Branch)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException("Doctor", id);

        await _tenantScope.EnsureHospitalAccessAsync(doctor.HospitalId, "GetDoctorById", cancellationToken);
        if (doctor.PrimaryBranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(doctor.HospitalId, doctor.PrimaryBranchId.Value, "GetDoctorById", cancellationToken);

        return ToDto(doctor);
    }

    public async Task<DoctorDto> CreateDoctorAsync(CreateDoctorRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateDoctor", cancellationToken);

        var hospital = await _dbContext.Hospitals.FirstOrDefaultAsync(h => h.Id == request.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        if (!hospital.IsActive)
            throw new ConflictException("Cannot register a doctor under an inactive hospital.", "HOSPITAL_INACTIVE");

        if (request.PrimaryBranchId.HasValue)
        {
            var branch = await _dbContext.HospitalBranches.FirstOrDefaultAsync(b => b.Id == request.PrimaryBranchId.Value, cancellationToken);
            if (branch is null || branch.HospitalId != request.HospitalId)
                throw new ValidationAppException(["Primary branch does not belong to the specified hospital."]);
            await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.PrimaryBranchId.Value, "CreateDoctor", cancellationToken);
        }

        var regNo = request.MedicalRegistrationNumber.Trim().ToUpperInvariant();
        if (await _dbContext.Doctors.AnyAsync(d => d.HospitalId == request.HospitalId && d.MedicalRegistrationNumber == regNo, cancellationToken))
        {
            throw new ConflictException($"Medical registration number '{regNo}' is already registered in this hospital.", "DUPLICATE_MEDICAL_REG");
        }

        if (request.UserId.HasValue)
        {
            await ValidateUserLinkAsync(request.UserId.Value, request.HospitalId, excludeDoctorId: null, cancellationToken);
        }

        var doctorCode = await _sequenceService.NextFormattedNumberAsync(
            request.HospitalId, "DOCTOR_CODE", "DOC", "GLOBAL", 5, cancellationToken);

        var doctor = new Doctor
        {
            HospitalId = request.HospitalId,
            PrimaryBranchId = request.PrimaryBranchId,
            UserId = request.UserId,
            DoctorCode = doctorCode,
            EmployeeCode = string.IsNullOrWhiteSpace(request.EmployeeCode) ? null : request.EmployeeCode.Trim(),
            FullName = request.FullName.Trim(),
            Gender = request.Gender?.Trim(),
            DateOfBirth = request.DateOfBirth,
            ContactNumber = request.ContactNumber.Trim(),
            Email = request.Email.Trim(),
            MedicalRegistrationNumber = regNo,
            Qualification = request.Qualification.Trim(),
            Specialization = request.Specialization.Trim(),
            ExperienceYears = request.ExperienceYears,
            ConsultationFee = request.ConsultationFee,
            DefaultSlotDurationMinutes = request.DefaultSlotDurationMinutes,
            Bio = request.Bio?.Trim(),
            EmploymentStatus = StaffEmploymentStatus.Active,
            IsActive = true
        };

        _dbContext.Doctors.Add(doctor);

        if (request.Departments is { Count: > 0 })
        {
            await ApplyDoctorDepartmentsAsync(doctor, request.Departments, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Doctors",
            "DOCTOR_CREATED",
            "Doctor",
            doctor.Id.ToString(),
            $"Registered doctor '{doctor.FullName}' ({doctor.DoctorCode}, Reg# {doctor.MedicalRegistrationNumber}).",
            AuditActionStatus.Success,
            hospitalId: doctor.HospitalId,
            branchId: doctor.PrimaryBranchId,
            cancellationToken: cancellationToken);

        return await GetDoctorByIdAsync(doctor.Id, cancellationToken);
    }

    public async Task<DoctorDto> UpdateDoctorAsync(Guid id, UpdateDoctorRequest request, CancellationToken cancellationToken = default)
    {
        var doctor = await _dbContext.Doctors
            .Include(d => d.DoctorDepartments)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException("Doctor", id);

        await _tenantScope.EnsureHospitalAccessAsync(doctor.HospitalId, "UpdateDoctor", cancellationToken);

        if (request.PrimaryBranchId.HasValue)
        {
            var branch = await _dbContext.HospitalBranches.FirstOrDefaultAsync(b => b.Id == request.PrimaryBranchId.Value, cancellationToken);
            if (branch is null || branch.HospitalId != doctor.HospitalId)
                throw new ValidationAppException(["Primary branch does not belong to the doctor's hospital."]);
            await _tenantScope.EnsureBranchAccessAsync(doctor.HospitalId, request.PrimaryBranchId.Value, "UpdateDoctor", cancellationToken);
        }

        var regNo = request.MedicalRegistrationNumber.Trim().ToUpperInvariant();
        if (await _dbContext.Doctors.AnyAsync(d => d.Id != id && d.HospitalId == doctor.HospitalId && d.MedicalRegistrationNumber == regNo, cancellationToken))
        {
            throw new ConflictException($"Medical registration number '{regNo}' is already registered in this hospital.", "DUPLICATE_MEDICAL_REG");
        }

        if (request.UserId.HasValue)
        {
            await ValidateUserLinkAsync(request.UserId.Value, doctor.HospitalId, excludeDoctorId: id, cancellationToken);
        }

        doctor.PrimaryBranchId = request.PrimaryBranchId;
        doctor.UserId = request.UserId;
        doctor.EmployeeCode = string.IsNullOrWhiteSpace(request.EmployeeCode) ? null : request.EmployeeCode.Trim();
        doctor.FullName = request.FullName.Trim();
        doctor.Gender = request.Gender?.Trim();
        doctor.DateOfBirth = request.DateOfBirth;
        doctor.ContactNumber = request.ContactNumber.Trim();
        doctor.Email = request.Email.Trim();
        doctor.MedicalRegistrationNumber = regNo;
        doctor.Qualification = request.Qualification.Trim();
        doctor.Specialization = request.Specialization.Trim();
        doctor.ExperienceYears = request.ExperienceYears;
        doctor.ConsultationFee = request.ConsultationFee;
        doctor.DefaultSlotDurationMinutes = request.DefaultSlotDurationMinutes;
        doctor.Bio = request.Bio?.Trim();
        doctor.EmploymentStatus = request.EmploymentStatus;

        if (request.Departments is not null)
        {
            _dbContext.DoctorDepartments.RemoveRange(doctor.DoctorDepartments);
            await ApplyDoctorDepartmentsAsync(doctor, request.Departments, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Doctors",
            "DOCTOR_UPDATED",
            "Doctor",
            doctor.Id.ToString(),
            $"Updated doctor '{doctor.FullName}' ({doctor.DoctorCode}).",
            AuditActionStatus.Success,
            hospitalId: doctor.HospitalId,
            branchId: doctor.PrimaryBranchId,
            cancellationToken: cancellationToken);

        return await GetDoctorByIdAsync(doctor.Id, cancellationToken);
    }

    public async Task SetDoctorStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var doctor = await _dbContext.Doctors.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException("Doctor", id);

        await _tenantScope.EnsureHospitalAccessAsync(doctor.HospitalId, "SetDoctorStatus", cancellationToken);

        doctor.IsActive = request.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Doctors",
            request.IsActive ? "DOCTOR_ACTIVATED" : "DOCTOR_DEACTIVATED",
            "Doctor",
            doctor.Id.ToString(),
            $"{(request.IsActive ? "Activated" : "Deactivated")} doctor '{doctor.FullName}'.",
            AuditActionStatus.Success,
            hospitalId: doctor.HospitalId,
            branchId: doctor.PrimaryBranchId,
            cancellationToken: cancellationToken);
    }

    private async Task ValidateUserLinkAsync(Guid userId, Guid hospitalId, Guid? excludeDoctorId, CancellationToken cancellationToken)
    {
        var userExists = await _dbContext.Users.AnyAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);
        if (!userExists)
            throw new NotFoundException("User", userId);

        var alreadyLinked = await _dbContext.Doctors.AnyAsync(
            d => d.UserId == userId && d.HospitalId == hospitalId && (!excludeDoctorId.HasValue || d.Id != excludeDoctorId.Value),
            cancellationToken);

        if (alreadyLinked)
            throw new ConflictException("This user account is already linked to another doctor profile in this hospital.", "USER_ALREADY_LINKED");
    }

    private async Task ApplyDoctorDepartmentsAsync(
        Doctor doctor,
        IReadOnlyList<DoctorDepartmentAssignmentInput> inputs,
        CancellationToken cancellationToken)
    {
        var deptIds = inputs.Select(i => i.DepartmentId).Distinct().ToList();
        var departments = await _dbContext.Departments
            .Where(d => deptIds.Contains(d.Id))
            .ToListAsync(cancellationToken);

        if (departments.Count != deptIds.Count || departments.Any(d => d.HospitalId != doctor.HospitalId))
        {
            throw new ValidationAppException(["All assigned departments must exist and belong to the doctor's hospital."]);
        }

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        foreach (var input in inputs.DistinctBy(i => i.DepartmentId))
        {
            var branchId = input.BranchId ?? departments.First(d => d.Id == input.DepartmentId).BranchId ?? doctor.PrimaryBranchId;
            if (branchId.HasValue)
            {
                var validBranch = await _dbContext.HospitalBranches
                    .AnyAsync(b => b.Id == branchId.Value && b.HospitalId == doctor.HospitalId, cancellationToken);
                if (!validBranch)
                    throw new ValidationAppException(["Assigned branch does not belong to the doctor's hospital."]);
            }

            _dbContext.DoctorDepartments.Add(new DoctorDepartment
            {
                DoctorId = doctor.Id,
                DepartmentId = input.DepartmentId,
                BranchId = branchId,
                IsPrimary = input.IsPrimary,
                AssignedAtUtc = DateTime.UtcNow,
                AssignedBy = actor
            });
        }
    }

    private static DoctorDto ToDto(Doctor d) =>
        new(
            d.Id,
            d.HospitalId,
            d.Hospital?.Name ?? string.Empty,
            d.PrimaryBranchId,
            d.PrimaryBranch?.Name,
            d.UserId,
            d.DoctorCode,
            d.EmployeeCode,
            d.FullName,
            d.Gender,
            d.DateOfBirth,
            d.ContactNumber,
            d.Email,
            d.MedicalRegistrationNumber,
            d.Qualification,
            d.Specialization,
            d.ExperienceYears,
            d.ConsultationFee,
            d.DefaultSlotDurationMinutes,
            d.Bio,
            d.EmploymentStatus,
            d.IsActive,
            d.DoctorDepartments.Select(dd => new DoctorDepartmentDto(
                dd.DepartmentId,
                dd.Department?.Name ?? string.Empty,
                dd.BranchId,
                dd.Branch?.Name,
                dd.IsPrimary)).ToList(),
            d.CreatedAtUtc,
            d.UpdatedAtUtc);
}

public sealed class StaffService : IStaffService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly IAuditService _auditService;

    public StaffService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _auditService = auditService;
    }

    public async Task<PagedResult<StaffMemberDto>> GetStaffAsync(StaffListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.StaffMembers
            .AsNoTracking()
            .Include(s => s.Hospital)
            .Include(s => s.Branch)
            .Include(s => s.Department)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(s => allowedHospitals.Contains(s.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(s => !s.BranchId.HasValue || allowedBranches.Contains(s.BranchId.Value));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepts = _currentUser.AssignedDepartmentIds;
                q = q.Where(s => !s.DepartmentId.HasValue || allowedDepts.Contains(s.DepartmentId.Value));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListStaff", cancellationToken);
            q = q.Where(s => s.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
            q = q.Where(s => s.BranchId == query.BranchId.Value);

        if (query.DepartmentId.HasValue)
            q = q.Where(s => s.DepartmentId == query.DepartmentId.Value);

        if (!string.IsNullOrWhiteSpace(query.StaffCategory))
        {
            var cat = query.StaffCategory.Trim();
            q = q.Where(s => s.StaffCategory == cat);
        }

        if (query.IsActive.HasValue)
            q = q.Where(s => s.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(s =>
                s.FullName.Contains(term) ||
                s.StaffCode.Contains(term) ||
                s.Email.Contains(term) ||
                s.Designation.Contains(term) ||
                (s.EmployeeCode != null && s.EmployeeCode.Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(s => s.FullName)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(s => new StaffMemberDto(
                s.Id, s.HospitalId, s.Hospital.Name, s.BranchId, s.Branch != null ? s.Branch.Name : null,
                s.DepartmentId, s.Department != null ? s.Department.Name : null, s.UserId,
                s.StaffCode, s.EmployeeCode, s.FullName, s.ContactNumber, s.Email,
                s.Designation, s.StaffCategory, s.JoiningDate, s.EmploymentStatus, s.IsActive,
                s.CreatedAtUtc, s.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<StaffMemberDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<StaffMemberDto> GetStaffByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var staff = await _dbContext.StaffMembers
            .AsNoTracking()
            .Include(s => s.Hospital)
            .Include(s => s.Branch)
            .Include(s => s.Department)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("StaffMember", id);

        await _tenantScope.EnsureHospitalAccessAsync(staff.HospitalId, "GetStaffById", cancellationToken);
        if (staff.BranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(staff.HospitalId, staff.BranchId.Value, "GetStaffById", cancellationToken);
        if (staff.DepartmentId.HasValue)
            await _tenantScope.EnsureDepartmentAccessAsync(staff.HospitalId, staff.DepartmentId.Value, "GetStaffById", cancellationToken);

        return new StaffMemberDto(
            staff.Id, staff.HospitalId, staff.Hospital.Name, staff.BranchId, staff.Branch?.Name,
            staff.DepartmentId, staff.Department?.Name, staff.UserId, staff.StaffCode, staff.EmployeeCode,
            staff.FullName, staff.ContactNumber, staff.Email, staff.Designation, staff.StaffCategory,
            staff.JoiningDate, staff.EmploymentStatus, staff.IsActive, staff.CreatedAtUtc, staff.UpdatedAtUtc);
    }

    public async Task<StaffMemberDto> CreateStaffAsync(CreateStaffMemberRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateStaff", cancellationToken);

        var hospital = await _dbContext.Hospitals.FirstOrDefaultAsync(h => h.Id == request.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        if (!hospital.IsActive)
            throw new ConflictException("Cannot register staff under an inactive hospital.", "HOSPITAL_INACTIVE");

        await ValidateBranchAndDeptAsync(request.HospitalId, request.BranchId, request.DepartmentId, cancellationToken);

        if (request.UserId.HasValue)
        {
            await ValidateUserLinkAsync(request.UserId.Value, request.HospitalId, excludeStaffId: null, cancellationToken);
        }

        var staffCode = await _sequenceService.NextFormattedNumberAsync(
            request.HospitalId, "STAFF_CODE", "STF", "GLOBAL", 5, cancellationToken);

        var staff = new StaffMember
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            DepartmentId = request.DepartmentId,
            UserId = request.UserId,
            StaffCode = staffCode,
            EmployeeCode = string.IsNullOrWhiteSpace(request.EmployeeCode) ? null : request.EmployeeCode.Trim(),
            FullName = request.FullName.Trim(),
            ContactNumber = request.ContactNumber.Trim(),
            Email = request.Email.Trim(),
            Designation = request.Designation.Trim(),
            StaffCategory = request.StaffCategory.Trim(),
            JoiningDate = request.JoiningDate,
            EmploymentStatus = StaffEmploymentStatus.Active,
            IsActive = true
        };

        _dbContext.StaffMembers.Add(staff);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Staff",
            "STAFF_CREATED",
            "StaffMember",
            staff.Id.ToString(),
            $"Registered staff member '{staff.FullName}' ({staff.StaffCode}, {staff.StaffCategory}).",
            AuditActionStatus.Success,
            hospitalId: staff.HospitalId,
            branchId: staff.BranchId,
            cancellationToken: cancellationToken);

        return await GetStaffByIdAsync(staff.Id, cancellationToken);
    }

    public async Task<StaffMemberDto> UpdateStaffAsync(Guid id, UpdateStaffMemberRequest request, CancellationToken cancellationToken = default)
    {
        var staff = await _dbContext.StaffMembers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("StaffMember", id);

        await _tenantScope.EnsureHospitalAccessAsync(staff.HospitalId, "UpdateStaff", cancellationToken);
        await ValidateBranchAndDeptAsync(staff.HospitalId, request.BranchId, request.DepartmentId, cancellationToken);

        if (request.UserId.HasValue)
        {
            await ValidateUserLinkAsync(request.UserId.Value, staff.HospitalId, excludeStaffId: id, cancellationToken);
        }

        staff.BranchId = request.BranchId;
        staff.DepartmentId = request.DepartmentId;
        staff.UserId = request.UserId;
        staff.EmployeeCode = string.IsNullOrWhiteSpace(request.EmployeeCode) ? null : request.EmployeeCode.Trim();
        staff.FullName = request.FullName.Trim();
        staff.ContactNumber = request.ContactNumber.Trim();
        staff.Email = request.Email.Trim();
        staff.Designation = request.Designation.Trim();
        staff.StaffCategory = request.StaffCategory.Trim();
        staff.JoiningDate = request.JoiningDate;
        staff.EmploymentStatus = request.EmploymentStatus;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Staff",
            "STAFF_UPDATED",
            "StaffMember",
            staff.Id.ToString(),
            $"Updated staff member '{staff.FullName}' ({staff.StaffCode}).",
            AuditActionStatus.Success,
            hospitalId: staff.HospitalId,
            branchId: staff.BranchId,
            cancellationToken: cancellationToken);

        return await GetStaffByIdAsync(staff.Id, cancellationToken);
    }

    public async Task SetStaffStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var staff = await _dbContext.StaffMembers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("StaffMember", id);

        await _tenantScope.EnsureHospitalAccessAsync(staff.HospitalId, "SetStaffStatus", cancellationToken);

        staff.IsActive = request.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Staff",
            request.IsActive ? "STAFF_ACTIVATED" : "STAFF_DEACTIVATED",
            "StaffMember",
            staff.Id.ToString(),
            $"{(request.IsActive ? "Activated" : "Deactivated")} staff member '{staff.FullName}'.",
            AuditActionStatus.Success,
            hospitalId: staff.HospitalId,
            branchId: staff.BranchId,
            cancellationToken: cancellationToken);
    }

    private async Task ValidateBranchAndDeptAsync(Guid hospitalId, Guid? branchId, Guid? departmentId, CancellationToken cancellationToken)
    {
        if (branchId.HasValue)
        {
            var validBranch = await _dbContext.HospitalBranches
                .AnyAsync(b => b.Id == branchId.Value && b.HospitalId == hospitalId, cancellationToken);
            if (!validBranch)
                throw new ValidationAppException(["Selected branch does not belong to the specified hospital."]);
            await _tenantScope.EnsureBranchAccessAsync(hospitalId, branchId.Value, "StaffBranchScope", cancellationToken);
        }

        if (departmentId.HasValue)
        {
            var validDept = await _dbContext.Departments
                .AnyAsync(d => d.Id == departmentId.Value && d.HospitalId == hospitalId, cancellationToken);
            if (!validDept)
                throw new ValidationAppException(["Selected department does not belong to the specified hospital."]);
            await _tenantScope.EnsureDepartmentAccessAsync(hospitalId, departmentId.Value, "StaffDeptScope", cancellationToken);
        }
    }

    private async Task ValidateUserLinkAsync(Guid userId, Guid hospitalId, Guid? excludeStaffId, CancellationToken cancellationToken)
    {
        var userExists = await _dbContext.Users.AnyAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);
        if (!userExists)
            throw new NotFoundException("User", userId);

        var alreadyLinked = await _dbContext.StaffMembers.AnyAsync(
            s => s.UserId == userId && s.HospitalId == hospitalId && (!excludeStaffId.HasValue || s.Id != excludeStaffId.Value),
            cancellationToken);

        if (alreadyLinked)
            throw new ConflictException("This user account is already linked to another staff profile in this hospital.", "USER_ALREADY_LINKED");
    }
}
