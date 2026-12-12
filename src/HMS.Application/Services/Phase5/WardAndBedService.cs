using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase5;

public sealed class WardAndBedService : IWardAndBedService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly IAuditService _auditService;

    public WardAndBedService(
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

    public async Task<IReadOnlyList<WardDto>> GetWardsAsync(WardListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Wards.AsNoTracking()
            .Include(w => w.Hospital)
            .Include(w => w.Branch)
            .Include(w => w.Department)
            .Include(w => w.Beds)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(w => allowedHospitals.Contains(w.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(w => allowedBranches.Contains(w.BranchId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListWards", cancellationToken);
            q = q.Where(w => w.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(w => w.BranchId == query.BranchId.Value);
        if (!string.IsNullOrWhiteSpace(query.WardCategory)) q = q.Where(w => w.WardCategory == query.WardCategory.Trim());
        if (query.IsActive.HasValue) q = q.Where(w => w.IsActive == query.IsActive.Value);

        return await q.OrderBy(w => w.Name)
            .Select(w => new WardDto
            {
                Id = w.Id,
                HospitalId = w.HospitalId,
                HospitalName = w.Hospital.Name,
                BranchId = w.BranchId,
                BranchName = w.Branch.Name,
                DepartmentId = w.DepartmentId,
                DepartmentName = w.Department != null ? w.Department.Name : null,
                Name = w.Name,
                Code = w.Code,
                WardCategory = w.WardCategory,
                Floor = w.Floor,
                TotalCapacity = w.TotalCapacity,
                TotalBedsCount = w.Beds.Count(b => b.IsActive),
                AvailableBedsCount = w.Beds.Count(b => b.IsActive && b.Status == BedStatus.Available),
                OccupiedBedsCount = w.Beds.Count(b => b.IsActive && b.Status == BedStatus.Occupied),
                IsActive = w.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<WardDto> CreateWardAsync(CreateWardRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateWard", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateWard", cancellationToken);

        var hospital = await _dbContext.Hospitals.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, cancellationToken)
            ?? throw new NotFoundException("Hospital", request.HospitalId);

        var branch = await _dbContext.HospitalBranches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, cancellationToken)
            ?? throw new ValidationAppException(["Invalid or inactive branch for this hospital."]);

        string? deptName = null;
        if (request.DepartmentId.HasValue)
        {
            var dept = await _dbContext.Departments.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.DepartmentId.Value && d.HospitalId == request.HospitalId, cancellationToken)
                ?? throw new ValidationAppException(["Department does not belong to this hospital."]);
            deptName = dept.Name;
        }

        var normCode = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Wards.AnyAsync(w => w.HospitalId == request.HospitalId && w.Code == normCode, cancellationToken))
            throw new ConflictException($"Ward code '{normCode}' already exists in this hospital.", "DUPLICATE_WARD_CODE");

        var entity = new Ward
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            DepartmentId = request.DepartmentId,
            Name = request.Name.Trim(),
            Code = normCode,
            WardCategory = request.WardCategory.Trim(),
            Floor = request.Floor?.Trim(),
            TotalCapacity = request.TotalCapacity,
            Description = request.Description?.Trim(),
            IsActive = true
        };

        _dbContext.Wards.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "WARDS_BEDS",
            "WARD_CREATE",
            "Ward",
            entity.Id.ToString(),
            $"Created ward {entity.Name} ({entity.Code})",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return new WardDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            HospitalName = hospital.Name,
            BranchId = entity.BranchId,
            BranchName = branch.Name,
            DepartmentId = entity.DepartmentId,
            DepartmentName = deptName,
            Name = entity.Name,
            Code = entity.Code,
            WardCategory = entity.WardCategory,
            Floor = entity.Floor,
            TotalCapacity = entity.TotalCapacity,
            IsActive = entity.IsActive
        };
    }

    public async Task<IReadOnlyList<RoomDto>> GetRoomsAsync(Guid hospitalId, Guid? wardId, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, "ListRooms", cancellationToken);

        var q = _dbContext.Rooms.AsNoTracking()
            .Include(r => r.Ward)
            .Where(r => r.HospitalId == hospitalId);

        if (_currentUser.AssignedBranchIds.Count > 0 && !_currentUser.IsSuperAdmin)
        {
            var branches = _currentUser.AssignedBranchIds;
            q = q.Where(r => branches.Contains(r.BranchId));
        }

        if (wardId.HasValue) q = q.Where(r => r.WardId == wardId.Value);

        return await q.OrderBy(r => r.RoomNumber)
            .Select(r => new RoomDto
            {
                Id = r.Id,
                HospitalId = r.HospitalId,
                BranchId = r.BranchId,
                WardId = r.WardId,
                WardName = r.Ward.Name,
                RoomNumber = r.RoomNumber,
                RoomType = r.RoomType,
                DailyCharge = r.DailyCharge,
                IsActive = r.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<RoomDto> CreateRoomAsync(CreateRoomRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateRoom", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateRoom", cancellationToken);

        var ward = await _dbContext.Wards.AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == request.WardId && w.HospitalId == request.HospitalId && w.BranchId == request.BranchId && w.IsActive, cancellationToken)
            ?? throw new NotFoundException("Ward", request.WardId);

        var roomNum = request.RoomNumber.Trim().ToUpperInvariant();
        if (await _dbContext.Rooms.AnyAsync(r => r.WardId == request.WardId && r.RoomNumber == roomNum, cancellationToken))
            throw new ConflictException($"Room '{roomNum}' already exists in ward '{ward.Name}'.");

        var entity = new Room
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            WardId = request.WardId,
            RoomNumber = roomNum,
            RoomType = request.RoomType.Trim(),
            DailyCharge = request.DailyCharge,
            IsActive = true
        };

        _dbContext.Rooms.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new RoomDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            BranchId = entity.BranchId,
            WardId = entity.WardId,
            WardName = ward.Name,
            RoomNumber = entity.RoomNumber,
            RoomType = entity.RoomType,
            DailyCharge = entity.DailyCharge,
            IsActive = entity.IsActive
        };
    }

    public async Task<IReadOnlyList<BedDto>> GetBedsAsync(BedListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Beds.AsNoTracking()
            .Include(b => b.Hospital)
            .Include(b => b.Branch)
            .Include(b => b.Ward)
            .Include(b => b.Room)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(b => allowedHospitals.Contains(b.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(b => allowedBranches.Contains(b.BranchId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListBeds", cancellationToken);
            q = q.Where(b => b.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(b => b.BranchId == query.BranchId.Value);
        if (query.WardId.HasValue) q = q.Where(b => b.WardId == query.WardId.Value);
        if (query.Status.HasValue) q = q.Where(b => b.Status == query.Status.Value);
        if (!string.IsNullOrWhiteSpace(query.BedCategory)) q = q.Where(b => b.BedCategory == query.BedCategory.Trim());
        if (query.IsActive.HasValue) q = q.Where(b => b.IsActive == query.IsActive.Value);

        return await q.OrderBy(b => b.Ward.Name).ThenBy(b => b.BedNumber)
            .Select(b => new BedDto
            {
                Id = b.Id,
                HospitalId = b.HospitalId,
                HospitalName = b.Hospital.Name,
                BranchId = b.BranchId,
                BranchName = b.Branch.Name,
                WardId = b.WardId,
                WardName = b.Ward.Name,
                RoomId = b.RoomId,
                RoomNumber = b.Room != null ? b.Room.RoomNumber : null,
                BedNumber = b.BedNumber,
                BedCategory = b.BedCategory,
                DailyRate = b.DailyRate,
                Status = b.Status,
                CurrentAdmissionId = b.CurrentAdmissionId,
                IsActive = b.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<BedDto> CreateBedAsync(CreateBedRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateBed", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateBed", cancellationToken);

        var ward = await _dbContext.Wards.AsNoTracking()
            .Include(w => w.Hospital)
            .Include(w => w.Branch)
            .FirstOrDefaultAsync(w => w.Id == request.WardId && w.HospitalId == request.HospitalId && w.BranchId == request.BranchId && w.IsActive, cancellationToken)
            ?? throw new NotFoundException("Ward", request.WardId);

        string? roomNum = null;
        if (request.RoomId.HasValue)
        {
            var room = await _dbContext.Rooms.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == request.RoomId.Value && r.WardId == ward.Id, cancellationToken)
                ?? throw new ValidationAppException(["Selected room does not belong to the chosen ward."]);
            roomNum = room.RoomNumber;
        }

        var bedNo = request.BedNumber.Trim().ToUpperInvariant();
        if (await _dbContext.Beds.AnyAsync(b => b.WardId == request.WardId && b.BedNumber == bedNo, cancellationToken))
            throw new ConflictException($"Bed '{bedNo}' already exists in ward '{ward.Name}'.", "DUPLICATE_BED");

        var entity = new Bed
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            WardId = request.WardId,
            RoomId = request.RoomId,
            BedNumber = bedNo,
            BedCategory = request.BedCategory.Trim(),
            DailyRate = request.DailyRate,
            Status = BedStatus.Available,
            IsActive = true
        };

        _dbContext.Beds.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "WARDS_BEDS",
            "BED_CREATE",
            "Bed",
            entity.Id.ToString(),
            $"Created bed {ward.Code}/{entity.BedNumber}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return new BedDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            HospitalName = ward.Hospital.Name,
            BranchId = entity.BranchId,
            BranchName = ward.Branch.Name,
            WardId = entity.WardId,
            WardName = ward.Name,
            RoomId = entity.RoomId,
            RoomNumber = roomNum,
            BedNumber = entity.BedNumber,
            BedCategory = entity.BedCategory,
            DailyRate = entity.DailyRate,
            Status = entity.Status,
            IsActive = entity.IsActive
        };
    }

    public async Task<BedDto> UpdateBedStatusAsync(Guid bedId, UpdateBedStatusRequest request, CancellationToken cancellationToken = default)
    {
        var bed = await _dbContext.Beds
            .Include(b => b.Hospital)
            .Include(b => b.Branch)
            .Include(b => b.Ward)
            .Include(b => b.Room)
            .FirstOrDefaultAsync(b => b.Id == bedId, cancellationToken)
            ?? throw new NotFoundException("Bed", bedId);

        await _tenantScope.EnsureHospitalAccessAsync(bed.HospitalId, "UpdateBedStatus", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(bed.HospitalId, bed.BranchId, "UpdateBedStatus", cancellationToken);

        if (bed.Status == BedStatus.Occupied || bed.CurrentAdmissionId.HasValue)
            throw new ConflictException("An occupied bed cannot have its status overwritten manually; use IPD bed transfer or discharge.");

        if (request.Status == BedStatus.Occupied)
            throw new ValidationAppException(["Beds become Occupied only through IPD admission or bed allocation."]);

        var old = bed.Status;
        bed.Status = request.Status;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "WARDS_BEDS",
            "BED_STATUS_UPDATE",
            "Bed",
            bed.Id.ToString(),
            $"Updated bed {bed.BedNumber} status from {old} to {bed.Status}",
            AuditActionStatus.Success,
            hospitalId: bed.HospitalId,
            branchId: bed.BranchId,
            cancellationToken: cancellationToken);

        return new BedDto
        {
            Id = bed.Id,
            HospitalId = bed.HospitalId,
            HospitalName = bed.Hospital.Name,
            BranchId = bed.BranchId,
            BranchName = bed.Branch.Name,
            WardId = bed.WardId,
            WardName = bed.Ward.Name,
            RoomId = bed.RoomId,
            RoomNumber = bed.Room?.RoomNumber,
            BedNumber = bed.BedNumber,
            BedCategory = bed.BedCategory,
            DailyRate = bed.DailyRate,
            Status = bed.Status,
            CurrentAdmissionId = bed.CurrentAdmissionId,
            IsActive = bed.IsActive
        };
    }
}
