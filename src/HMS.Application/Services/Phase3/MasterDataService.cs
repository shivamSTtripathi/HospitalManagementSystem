using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.MasterData;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase3;

public sealed class MasterDataService : IMasterDataService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly IAuditService _auditService;

    public MasterDataService(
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

    public async Task<IReadOnlyList<MasterDataCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.MasterDataCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new MasterDataCategoryDto(
                c.Id, c.Code, c.Name, c.Description, c.IsSystemCategory, c.IsActive, c.Values.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<MasterDataValueDto>> GetValuesAsync(MasterDataQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.MasterDataValues
            .AsNoTracking()
            .Include(v => v.Category)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(v => !v.HospitalId.HasValue || allowedHospitals.Contains(v.HospitalId.Value));
        }
        else if (query.HospitalId.HasValue)
        {
            q = q.Where(v => !v.HospitalId.HasValue || v.HospitalId == query.HospitalId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.CategoryCode))
        {
            var code = query.CategoryCode.Trim().ToUpperInvariant();
            q = q.Where(v => v.Category.Code == code);
        }

        if (query.IsActive.HasValue)
        {
            q = q.Where(v => v.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(v => v.Name.Contains(term) || v.Code.Contains(term) || v.Category.Name.Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(v => v.Category.Name)
            .ThenBy(v => v.DisplayOrder)
            .ThenBy(v => v.Name)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(v => new MasterDataValueDto(
                v.Id, v.CategoryId, v.Category.Code, v.HospitalId, v.Code, v.Name,
                v.Description, v.DisplayOrder, v.IsSystemValue, v.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<MasterDataValueDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<MasterDataValueDto> CreateValueAsync(CreateMasterDataValueRequest request, CancellationToken cancellationToken = default)
    {
        var catCode = request.CategoryCode.Trim().ToUpperInvariant();
        var category = await _dbContext.MasterDataCategories
            .FirstOrDefaultAsync(c => c.Code == catCode && c.IsActive, cancellationToken);

        if (category is null)
            throw new NotFoundException("MasterDataCategory", catCode);

        if (request.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId.Value, "CreateMasterDataValue", cancellationToken);
        }
        else if (!_currentUser.IsSuperAdmin)
        {
            throw new ForbiddenException("Only Super Administrators can create global master data values.");
        }

        var valCode = request.Code.Trim().ToUpperInvariant();
        var exists = await _dbContext.MasterDataValues.AnyAsync(
            v => v.CategoryId == category.Id && v.HospitalId == request.HospitalId && v.Code == valCode,
            cancellationToken);

        if (exists)
            throw new ConflictException($"Master data code '{valCode}' already exists in category '{catCode}'.", "DUPLICATE_MASTER_VALUE");

        var entity = new MasterDataValue
        {
            CategoryId = category.Id,
            HospitalId = request.HospitalId,
            Code = valCode,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsSystemValue = false,
            IsActive = true
        };

        _dbContext.MasterDataValues.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "MasterData",
            "MASTER_VALUE_CREATED",
            "MasterDataValue",
            entity.Id.ToString(),
            $"Created master data value '{entity.Name}' ({entity.Code}) in '{catCode}'.",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return new MasterDataValueDto(
            entity.Id, entity.CategoryId, category.Code, entity.HospitalId, entity.Code,
            entity.Name, entity.Description, entity.DisplayOrder, entity.IsSystemValue, entity.IsActive);
    }

    public async Task<MasterDataValueDto> UpdateValueAsync(Guid id, UpdateMasterDataValueRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.MasterDataValues
            .Include(v => v.Category)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (entity is null)
            throw new NotFoundException("MasterDataValue", id);

        if (entity.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId.Value, "UpdateMasterDataValue", cancellationToken);
        }
        else if (!_currentUser.IsSuperAdmin)
        {
            throw new ForbiddenException("Only Super Administrators can modify global master data values.");
        }

        entity.Name = request.Name.Trim();
        entity.Description = request.Description?.Trim();
        entity.DisplayOrder = request.DisplayOrder;
        entity.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "MasterData",
            "MASTER_VALUE_UPDATED",
            "MasterDataValue",
            entity.Id.ToString(),
            $"Updated master data value '{entity.Name}' (Active={entity.IsActive}).",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return new MasterDataValueDto(
            entity.Id, entity.CategoryId, entity.Category.Code, entity.HospitalId, entity.Code,
            entity.Name, entity.Description, entity.DisplayOrder, entity.IsSystemValue, entity.IsActive);
    }

    public async Task DeleteValueAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.MasterDataValues
            .Include(v => v.Category)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (entity is null)
            throw new NotFoundException("MasterDataValue", id);

        if (entity.IsSystemValue)
            throw new ForbiddenException("System reference master data values cannot be deleted; deactivate instead.");

        if (entity.HospitalId.HasValue)
            await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId.Value, "DeleteMasterDataValue", cancellationToken);
        else if (!_currentUser.IsSuperAdmin)
            throw new ForbiddenException("Only Super Administrators can delete global master data values.");

        var isReferenced = await IsReferencedAsync(entity.Category.Code, entity.Name, cancellationToken);
        if (isReferenced)
            throw new ConflictException($"Master data value '{entity.Name}' is referenced by existing hospital records and cannot be deleted.", "MASTER_DATA_IN_USE");

        _dbContext.MasterDataValues.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "MasterData",
            "MASTER_VALUE_DELETED",
            "MasterDataValue",
            entity.Id.ToString(),
            $"Deleted master data value '{entity.Name}'.",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);
    }

    private async Task<bool> IsReferencedAsync(string categoryCode, string name, CancellationToken cancellationToken)
    {
        return categoryCode switch
        {
            "HOSPITAL_TYPE" => await _dbContext.Hospitals.AnyAsync(h => h.HospitalType == name, cancellationToken),
            "DEPARTMENT_CATEGORY" => await _dbContext.Departments.AnyAsync(d => d.Category == name, cancellationToken),
            "DOCTOR_SPECIALIZATION" => await _dbContext.Doctors.AnyAsync(d => d.Specialization == name, cancellationToken),
            "STAFF_CATEGORY" => await _dbContext.StaffMembers.AnyAsync(s => s.StaffCategory == name, cancellationToken),
            "DESIGNATION" => await _dbContext.StaffMembers.AnyAsync(s => s.Designation == name, cancellationToken),
            "BLOOD_GROUP" => await _dbContext.Patients.AnyAsync(p => p.BloodGroup == name, cancellationToken),
            "GENDER" => await _dbContext.Patients.AnyAsync(p => p.Gender == name, cancellationToken),
            "PATIENT_TYPE" => await _dbContext.Patients.AnyAsync(p => p.PatientType == name, cancellationToken),
            _ => false
        };
    }
}
