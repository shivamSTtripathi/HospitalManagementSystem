using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase3;

public sealed class HospitalService : IHospitalService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly IAuditService _auditService;

    public HospitalService(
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

    public async Task<PagedResult<HospitalDto>> GetHospitalsAsync(HospitalListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Hospitals.AsNoTracking();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(h => allowedHospitals.Contains(h.Id));
        }

        if (!string.IsNullOrWhiteSpace(query.HospitalType))
        {
            var t = query.HospitalType.Trim();
            q = q.Where(h => h.HospitalType == t);
        }

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim();
            q = q.Where(h => h.City.Contains(city));
        }

        if (query.IsActive.HasValue)
            q = q.Where(h => h.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(h => h.Name.Contains(term) || h.Code.Contains(term) || h.City.Contains(term) || h.Email.Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);

        q = query.SortBy?.ToLowerInvariant() switch
        {
            "code" => query.SortDescending ? q.OrderByDescending(h => h.Code) : q.OrderBy(h => h.Code),
            "city" => query.SortDescending ? q.OrderByDescending(h => h.City) : q.OrderBy(h => h.City),
            _ => query.SortDescending ? q.OrderByDescending(h => h.Name) : q.OrderBy(h => h.Name)
        };

        var items = await q
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(h => new HospitalDto(
                h.Id, h.Name, h.Code, h.RegistrationNumber, h.LicenseNumber, h.HospitalType,
                h.AddressLine1, h.AddressLine2, h.City, h.State, h.PinCode, h.Country,
                h.ContactNumber, h.Email, h.Website, h.TimeZoneId, h.CurrencyCode, h.IsActive,
                h.Branches.Count, h.Departments.Count, h.CreatedAtUtc, h.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<HospitalDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<HospitalDto> GetHospitalByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(id, "GetHospitalById", cancellationToken);

        var h = await _dbContext.Hospitals
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new HospitalDto(
                x.Id, x.Name, x.Code, x.RegistrationNumber, x.LicenseNumber, x.HospitalType,
                x.AddressLine1, x.AddressLine2, x.City, x.State, x.PinCode, x.Country,
                x.ContactNumber, x.Email, x.Website, x.TimeZoneId, x.CurrencyCode, x.IsActive,
                x.Branches.Count, x.Departments.Count, x.CreatedAtUtc, x.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return h ?? throw new NotFoundException("Hospital", id);
    }

    public async Task<HospitalDto> CreateHospitalAsync(CreateHospitalRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsSuperAdmin)
        {
            throw new ForbiddenException("Only platform administrators may register new hospitals.");
        }

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Hospitals.AnyAsync(h => h.Code == normalizedCode, cancellationToken))
        {
            throw new ConflictException($"Hospital code '{normalizedCode}' already exists.", "DUPLICATE_HOSPITAL_CODE");
        }

        var hospital = new Hospital
        {
            Name = request.Name.Trim(),
            Code = normalizedCode,
            RegistrationNumber = request.RegistrationNumber?.Trim(),
            LicenseNumber = request.LicenseNumber?.Trim(),
            HospitalType = request.HospitalType.Trim(),
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = request.AddressLine2?.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PinCode = request.PinCode.Trim(),
            Country = request.Country.Trim(),
            ContactNumber = request.ContactNumber.Trim(),
            Email = request.Email.Trim(),
            Website = request.Website?.Trim(),
            TimeZoneId = request.TimeZoneId.Trim(),
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            IsActive = true
        };

        _dbContext.Hospitals.Add(hospital);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Hospitals",
            "HOSPITAL_CREATED",
            "Hospital",
            hospital.Id.ToString(),
            $"Registered hospital '{hospital.Name}' ({hospital.Code}).",
            AuditActionStatus.Success,
            hospitalId: hospital.Id,
            cancellationToken: cancellationToken);

        return await GetHospitalByIdAsync(hospital.Id, cancellationToken);
    }

    public async Task<HospitalDto> UpdateHospitalAsync(Guid id, UpdateHospitalRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(id, "UpdateHospital", cancellationToken);

        var hospital = await _dbContext.Hospitals.FirstOrDefaultAsync(h => h.Id == id, cancellationToken)
            ?? throw new NotFoundException("Hospital", id);

        hospital.Name = request.Name.Trim();
        hospital.RegistrationNumber = request.RegistrationNumber?.Trim();
        hospital.LicenseNumber = request.LicenseNumber?.Trim();
        hospital.HospitalType = request.HospitalType.Trim();
        hospital.AddressLine1 = request.AddressLine1.Trim();
        hospital.AddressLine2 = request.AddressLine2?.Trim();
        hospital.City = request.City.Trim();
        hospital.State = request.State.Trim();
        hospital.PinCode = request.PinCode.Trim();
        hospital.Country = request.Country.Trim();
        hospital.ContactNumber = request.ContactNumber.Trim();
        hospital.Email = request.Email.Trim();
        hospital.Website = request.Website?.Trim();
        hospital.TimeZoneId = request.TimeZoneId.Trim();
        hospital.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Hospitals",
            "HOSPITAL_UPDATED",
            "Hospital",
            hospital.Id.ToString(),
            $"Updated hospital '{hospital.Name}' ({hospital.Code}).",
            AuditActionStatus.Success,
            hospitalId: hospital.Id,
            cancellationToken: cancellationToken);

        return await GetHospitalByIdAsync(hospital.Id, cancellationToken);
    }

    public async Task SetHospitalStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsSuperAdmin)
            throw new ForbiddenException("Only platform administrators may activate or deactivate hospitals.");

        var hospital = await _dbContext.Hospitals.FirstOrDefaultAsync(h => h.Id == id, cancellationToken)
            ?? throw new NotFoundException("Hospital", id);

        hospital.IsActive = request.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Hospitals",
            request.IsActive ? "HOSPITAL_ACTIVATED" : "HOSPITAL_DEACTIVATED",
            "Hospital",
            hospital.Id.ToString(),
            $"{(request.IsActive ? "Activated" : "Deactivated")} hospital '{hospital.Name}'. Reason: {request.Reason ?? "N/A"}",
            AuditActionStatus.Success,
            hospitalId: hospital.Id,
            cancellationToken: cancellationToken);
    }
}

public sealed class BranchService : IBranchService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly IAuditService _auditService;

    public BranchService(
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

    public async Task<PagedResult<BranchDto>> GetBranchesAsync(BranchListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.HospitalBranches
            .AsNoTracking()
            .Include(b => b.Hospital)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(b => allowedHospitals.Contains(b.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(b => allowedBranches.Contains(b.Id));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListBranches", cancellationToken);
            q = q.Where(b => b.HospitalId == query.HospitalId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim();
            q = q.Where(b => b.City.Contains(city));
        }

        if (query.IsActive.HasValue)
            q = q.Where(b => b.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(b => b.Name.Contains(term) || b.Code.Contains(term) || b.City.Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(b => b.Hospital.Name)
            .ThenByDescending(b => b.IsMainBranch)
            .ThenBy(b => b.Name)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(b => new BranchDto(
                b.Id, b.HospitalId, b.Hospital.Name, b.Name, b.Code,
                b.AddressLine1, b.AddressLine2, b.City, b.State, b.PinCode, b.Country,
                b.ContactNumber, b.Email, b.IsMainBranch, b.IsActive, b.CreatedAtUtc, b.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<BranchDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<BranchDto> GetBranchByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var branch = await _dbContext.HospitalBranches
            .AsNoTracking()
            .Include(b => b.Hospital)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException("HospitalBranch", id);

        await _tenantScope.EnsureBranchAccessAsync(branch.HospitalId, branch.Id, "GetBranchById", cancellationToken);

        return new BranchDto(
            branch.Id, branch.HospitalId, branch.Hospital.Name, branch.Name, branch.Code,
            branch.AddressLine1, branch.AddressLine2, branch.City, branch.State, branch.PinCode, branch.Country,
            branch.ContactNumber, branch.Email, branch.IsMainBranch, branch.IsActive, branch.CreatedAtUtc, branch.UpdatedAtUtc);
    }

    public async Task<BranchDto> CreateBranchAsync(CreateBranchRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateBranch", cancellationToken);

        var hospital = await _dbContext.Hospitals.FirstOrDefaultAsync(h => h.Id == request.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        if (!hospital.IsActive)
            throw new ConflictException("Cannot add a branch to an inactive hospital.", "HOSPITAL_INACTIVE");

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.HospitalBranches.AnyAsync(b => b.HospitalId == request.HospitalId && b.Code == code, cancellationToken))
        {
            throw new ConflictException($"Branch code '{code}' already exists in hospital '{hospital.Name}'.", "DUPLICATE_BRANCH_CODE");
        }

        var branch = new HospitalBranch
        {
            HospitalId = request.HospitalId,
            Name = request.Name.Trim(),
            Code = code,
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = request.AddressLine2?.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PinCode = request.PinCode.Trim(),
            Country = request.Country.Trim(),
            ContactNumber = request.ContactNumber.Trim(),
            Email = request.Email.Trim(),
            IsMainBranch = request.IsMainBranch,
            IsActive = true
        };

        _dbContext.HospitalBranches.Add(branch);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Branches",
            "BRANCH_CREATED",
            "HospitalBranch",
            branch.Id.ToString(),
            $"Created branch '{branch.Name}' ({branch.Code}) under hospital '{hospital.Name}'.",
            AuditActionStatus.Success,
            hospitalId: branch.HospitalId,
            branchId: branch.Id,
            cancellationToken: cancellationToken);

        return await GetBranchByIdAsync(branch.Id, cancellationToken);
    }

    public async Task<BranchDto> UpdateBranchAsync(Guid id, UpdateBranchRequest request, CancellationToken cancellationToken = default)
    {
        var branch = await _dbContext.HospitalBranches.FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException("HospitalBranch", id);

        await _tenantScope.EnsureBranchAccessAsync(branch.HospitalId, branch.Id, "UpdateBranch", cancellationToken);

        branch.Name = request.Name.Trim();
        branch.AddressLine1 = request.AddressLine1.Trim();
        branch.AddressLine2 = request.AddressLine2?.Trim();
        branch.City = request.City.Trim();
        branch.State = request.State.Trim();
        branch.PinCode = request.PinCode.Trim();
        branch.Country = request.Country.Trim();
        branch.ContactNumber = request.ContactNumber.Trim();
        branch.Email = request.Email.Trim();
        branch.IsMainBranch = request.IsMainBranch;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Branches",
            "BRANCH_UPDATED",
            "HospitalBranch",
            branch.Id.ToString(),
            $"Updated branch '{branch.Name}' ({branch.Code}).",
            AuditActionStatus.Success,
            hospitalId: branch.HospitalId,
            branchId: branch.Id,
            cancellationToken: cancellationToken);

        return await GetBranchByIdAsync(branch.Id, cancellationToken);
    }

    public async Task SetBranchStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var branch = await _dbContext.HospitalBranches.FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException("HospitalBranch", id);

        await _tenantScope.EnsureBranchAccessAsync(branch.HospitalId, branch.Id, "SetBranchStatus", cancellationToken);

        branch.IsActive = request.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Branches",
            request.IsActive ? "BRANCH_ACTIVATED" : "BRANCH_DEACTIVATED",
            "HospitalBranch",
            branch.Id.ToString(),
            $"{(request.IsActive ? "Activated" : "Deactivated")} branch '{branch.Name}'.",
            AuditActionStatus.Success,
            hospitalId: branch.HospitalId,
            branchId: branch.Id,
            cancellationToken: cancellationToken);
    }
}

public sealed class DepartmentService : IDepartmentService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly IAuditService _auditService;

    public DepartmentService(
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

    public async Task<PagedResult<DepartmentDto>> GetDepartmentsAsync(DepartmentListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Departments
            .AsNoTracking()
            .Include(d => d.Hospital)
            .Include(d => d.Branch)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(d => allowedHospitals.Contains(d.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(d => !d.BranchId.HasValue || allowedBranches.Contains(d.BranchId.Value));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepts = _currentUser.AssignedDepartmentIds;
                q = q.Where(d => allowedDepts.Contains(d.Id));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListDepartments", cancellationToken);
            q = q.Where(d => d.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue)
            q = q.Where(d => d.BranchId == query.BranchId.Value);

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var cat = query.Category.Trim();
            q = q.Where(d => d.Category == cat);
        }

        if (query.IsActive.HasValue)
            q = q.Where(d => d.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(d => d.Name.Contains(term) || d.Code.Contains(term) || d.Category.Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(d => d.Hospital.Name)
            .ThenBy(d => d.Name)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(d => new DepartmentDto(
                d.Id, d.HospitalId, d.Hospital.Name, d.BranchId, d.Branch != null ? d.Branch.Name : null,
                d.Name, d.Code, d.Category, d.Description, d.DepartmentHeadName, d.ContactNumber, d.Email,
                d.IsActive, d.CreatedAtUtc, d.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<DepartmentDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<DepartmentDto> GetDepartmentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dept = await _dbContext.Departments
            .AsNoTracking()
            .Include(d => d.Hospital)
            .Include(d => d.Branch)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException("Department", id);

        await _tenantScope.EnsureDepartmentAccessAsync(dept.HospitalId, dept.Id, "GetDepartmentById", cancellationToken);
        if (dept.BranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(dept.HospitalId, dept.BranchId.Value, "GetDepartmentById", cancellationToken);

        return new DepartmentDto(
            dept.Id, dept.HospitalId, dept.Hospital.Name, dept.BranchId, dept.Branch?.Name,
            dept.Name, dept.Code, dept.Category, dept.Description, dept.DepartmentHeadName,
            dept.ContactNumber, dept.Email, dept.IsActive, dept.CreatedAtUtc, dept.UpdatedAtUtc);
    }

    public async Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateDepartment", cancellationToken);

        var hospital = await _dbContext.Hospitals.FirstOrDefaultAsync(h => h.Id == request.HospitalId, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        if (request.BranchId.HasValue)
        {
            var branch = await _dbContext.HospitalBranches.FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken);
            if (branch is null || branch.HospitalId != request.HospitalId)
                throw new ValidationAppException(["Selected branch does not belong to the specified hospital."]);

            await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId.Value, "CreateDepartment", cancellationToken);
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Departments.AnyAsync(d => d.HospitalId == request.HospitalId && d.BranchId == request.BranchId && d.Code == code, cancellationToken))
        {
            throw new ConflictException($"Department code '{code}' already exists in this hospital/branch scope.", "DUPLICATE_DEPARTMENT_CODE");
        }

        var dept = new Department
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            Name = request.Name.Trim(),
            Code = code,
            Category = request.Category.Trim(),
            Description = request.Description?.Trim(),
            DepartmentHeadName = request.DepartmentHeadName?.Trim(),
            ContactNumber = request.ContactNumber?.Trim(),
            Email = request.Email?.Trim(),
            IsActive = true
        };

        _dbContext.Departments.Add(dept);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Departments",
            "DEPARTMENT_CREATED",
            "Department",
            dept.Id.ToString(),
            $"Created department '{dept.Name}' ({dept.Code}) under hospital '{hospital.Name}'.",
            AuditActionStatus.Success,
            hospitalId: dept.HospitalId,
            branchId: dept.BranchId,
            cancellationToken: cancellationToken);

        return await GetDepartmentByIdAsync(dept.Id, cancellationToken);
    }

    public async Task<DepartmentDto> UpdateDepartmentAsync(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var dept = await _dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException("Department", id);

        await _tenantScope.EnsureDepartmentAccessAsync(dept.HospitalId, dept.Id, "UpdateDepartment", cancellationToken);

        if (request.BranchId.HasValue)
        {
            var branch = await _dbContext.HospitalBranches.FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken);
            if (branch is null || branch.HospitalId != dept.HospitalId)
                throw new ValidationAppException(["Selected branch does not belong to the department's hospital."]);

            await _tenantScope.EnsureBranchAccessAsync(dept.HospitalId, request.BranchId.Value, "UpdateDepartment", cancellationToken);
        }

        dept.BranchId = request.BranchId;
        dept.Name = request.Name.Trim();
        dept.Category = request.Category.Trim();
        dept.Description = request.Description?.Trim();
        dept.DepartmentHeadName = request.DepartmentHeadName?.Trim();
        dept.ContactNumber = request.ContactNumber?.Trim();
        dept.Email = request.Email?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Departments",
            "DEPARTMENT_UPDATED",
            "Department",
            dept.Id.ToString(),
            $"Updated department '{dept.Name}' ({dept.Code}).",
            AuditActionStatus.Success,
            hospitalId: dept.HospitalId,
            branchId: dept.BranchId,
            cancellationToken: cancellationToken);

        return await GetDepartmentByIdAsync(dept.Id, cancellationToken);
    }

    public async Task SetDepartmentStatusAsync(Guid id, EntityStatusUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var dept = await _dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException("Department", id);

        await _tenantScope.EnsureDepartmentAccessAsync(dept.HospitalId, dept.Id, "SetDepartmentStatus", cancellationToken);

        dept.IsActive = request.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Departments",
            request.IsActive ? "DEPARTMENT_ACTIVATED" : "DEPARTMENT_DEACTIVATED",
            "Department",
            dept.Id.ToString(),
            $"{(request.IsActive ? "Activated" : "Deactivated")} department '{dept.Name}'.",
            AuditActionStatus.Success,
            hospitalId: dept.HospitalId,
            branchId: dept.BranchId,
            cancellationToken: cancellationToken);
    }
}
