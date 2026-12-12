using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Operations;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase9;

public sealed class FacilityOperationsService : IFacilityOperationsService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public FacilityOperationsService(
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

    public async Task<IReadOnlyList<AmbulanceVehicleDto>> GetVehiclesAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.AmbulanceVehicles.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(v => allowed.Contains(v.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListAmbulanceVehicles", cancellationToken);
            q = q.Where(v => v.HospitalId == hospitalId.Value);
        }
        if (branchId.HasValue) q = q.Where(v => v.BranchId == branchId.Value);

        return await q.OrderBy(v => v.VehicleNumber)
            .Select(v => new AmbulanceVehicleDto
            {
                Id = v.Id,
                HospitalId = v.HospitalId,
                BranchId = v.BranchId,
                VehicleNumber = v.VehicleNumber,
                VehicleType = v.VehicleType,
                DriverName = v.DriverName,
                Status = v.Status,
                OdometerKm = v.OdometerKm
            }).ToListAsync(cancellationToken);
    }

    public async Task<AmbulanceVehicleDto> CreateVehicleAsync(CreateAmbulanceVehicleRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateAmbulanceVehicle", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateAmbulanceVehicle", cancellationToken);

        var reg = request.VehicleNumber.Trim().ToUpperInvariant();
        if (await _dbContext.AmbulanceVehicles.AnyAsync(v => v.HospitalId == request.HospitalId && v.VehicleNumber == reg, cancellationToken))
            throw new ConflictException($"Ambulance vehicle '{reg}' is already registered.");

        var vehicle = new AmbulanceVehicle
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            VehicleNumber = reg,
            VehicleType = request.VehicleType.Trim(),
            DriverName = request.DriverName?.Trim(),
            DriverPhone = request.DriverPhone?.Trim(),
            OdometerKm = request.OdometerKm,
            Status = AmbulanceStatus.Available,
            IsActive = true
        };

        _dbContext.AmbulanceVehicles.Add(vehicle);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetVehiclesAsync(request.HospitalId, request.BranchId, cancellationToken)).First(v => v.Id == vehicle.Id);
    }

    public async Task<IReadOnlyList<AmbulanceTripDto>> GetTripsAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.AmbulanceTrips.AsNoTracking()
            .Include(t => t.AmbulanceVehicle)
            .Include(t => t.Patient)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(t => allowed.Contains(t.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListAmbulanceTrips", cancellationToken);
            q = q.Where(t => t.HospitalId == hospitalId.Value);
        }

        var rows = await q.OrderByDescending(t => t.RequestedAtUtc).ToListAsync(cancellationToken);
        return rows.Select(t => new AmbulanceTripDto
        {
            Id = t.Id,
            TripNumber = t.TripNumber,
            AmbulanceVehicleId = t.AmbulanceVehicleId,
            VehicleNumber = t.AmbulanceVehicle.VehicleNumber,
            PatientName = t.Patient?.FullName,
            PickupLocation = t.PickupLocation,
            DropLocation = t.DropLocation,
            Status = t.Status,
            DistanceKm = t.DistanceKm
        }).ToList();
    }

    public async Task<AmbulanceTripDto> DispatchAmbulanceAsync(DispatchAmbulanceRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "DispatchAmbulance", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "DispatchAmbulance", cancellationToken);

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var vehicle = await _dbContext.AmbulanceVehicles
                .FirstOrDefaultAsync(v => v.Id == request.AmbulanceVehicleId && v.HospitalId == request.HospitalId && v.IsActive, ct)
                ?? throw new NotFoundException("AmbulanceVehicle", request.AmbulanceVehicleId);

            if (vehicle.Status != AmbulanceStatus.Available)
                throw new ConflictException($"Ambulance '{vehicle.VehicleNumber}' is currently {vehicle.Status} and cannot be dispatched.", "AMBULANCE_NOT_AVAILABLE");

            var dateScope = _dateTime.UtcNow.ToString("yyyyMMdd");
            var tripNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "AMB_TRIP_NO", $"{hospital.Code}-AMB-{dateScope}", dateScope, padWidth: 5, ct);

            vehicle.Status = AmbulanceStatus.OnTrip;
            var trip = new AmbulanceTrip
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                AmbulanceVehicleId = vehicle.Id,
                PatientId = request.PatientId,
                TripNumber = tripNo,
                PickupLocation = request.PickupLocation.Trim(),
                DropLocation = request.DropLocation.Trim(),
                EmergencyContact = request.EmergencyContact?.Trim(),
                RequestedAtUtc = _dateTime.UtcNow,
                DispatchedAtUtc = _dateTime.UtcNow,
                Status = AmbulanceTripStatus.Dispatched,
                Notes = request.Notes?.Trim()
            };

            _dbContext.AmbulanceTrips.Add(trip);
            await _dbContext.SaveChangesAsync(ct);
            return trip.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "AMBULANCE", "AMBULANCE_DISPATCHED", "AmbulanceTrip", id.ToString(),
            $"Dispatched ambulance from '{request.PickupLocation}' to '{request.DropLocation}'",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return (await GetTripsAsync(request.HospitalId, cancellationToken)).First(t => t.Id == id);
    }

    public async Task<AmbulanceTripDto> CompleteTripAsync(Guid tripId, CompleteAmbulanceTripRequest request, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.AmbulanceTrips.Include(t => t.AmbulanceVehicle)
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken)
            ?? throw new NotFoundException("AmbulanceTrip", tripId);

        await _tenantScope.EnsureHospitalAccessAsync(trip.HospitalId, "CompleteAmbulanceTrip", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(trip.HospitalId, trip.BranchId, "CompleteAmbulanceTrip", cancellationToken);

        if (trip.Status != AmbulanceTripStatus.Dispatched)
            throw new ConflictException($"Trip '{trip.TripNumber}' is not currently Dispatched.");

        trip.Status = AmbulanceTripStatus.Completed;
        trip.CompletedAtUtc = _dateTime.UtcNow;
        trip.DistanceKm = Math.Max(0, request.DistanceKm);
        trip.AmbulanceVehicle.OdometerKm += trip.DistanceKm;
        trip.AmbulanceVehicle.Status = AmbulanceStatus.Available;
        if (!string.IsNullOrWhiteSpace(request.Notes)) trip.Notes = request.Notes.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetTripsAsync(trip.HospitalId, cancellationToken)).First(t => t.Id == trip.Id);
    }

    public async Task<IReadOnlyList<FacilityEquipmentDto>> GetEquipmentAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.FacilityEquipments.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(e => allowed.Contains(e.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListFacilityEquipment", cancellationToken);
            q = q.Where(e => e.HospitalId == hospitalId.Value);
        }
        if (branchId.HasValue) q = q.Where(e => e.BranchId == branchId.Value);

        return await q.OrderBy(e => e.AssetCode)
            .Select(e => new FacilityEquipmentDto
            {
                Id = e.Id,
                AssetCode = e.AssetCode,
                Name = e.Name,
                Category = e.Category,
                Status = e.Status,
                NextMaintenanceDate = e.NextMaintenanceDate
            }).ToListAsync(cancellationToken);
    }

    public async Task<FacilityEquipmentDto> CreateEquipmentAsync(CreateFacilityEquipmentRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateFacilityEquipment", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateFacilityEquipment", cancellationToken);

        var code = request.AssetCode.Trim().ToUpperInvariant();
        if (await _dbContext.FacilityEquipments.AnyAsync(e => e.HospitalId == request.HospitalId && e.AssetCode == code, cancellationToken))
            throw new ConflictException($"Equipment asset '{code}' already exists.");

        var eq = new FacilityEquipment
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            DepartmentId = request.DepartmentId,
            AssetCode = code,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            SerialNumber = request.SerialNumber?.Trim(),
            NextMaintenanceDate = request.NextMaintenanceDate,
            Status = EquipmentStatus.Operational,
            IsActive = true
        };

        _dbContext.FacilityEquipments.Add(eq);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetEquipmentAsync(request.HospitalId, request.BranchId, cancellationToken)).First(e => e.Id == eq.Id);
    }

    public async Task<IReadOnlyList<MaintenanceTicketDto>> GetTicketsAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.MaintenanceTickets.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(t => allowed.Contains(t.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListMaintenanceTickets", cancellationToken);
            q = q.Where(t => t.HospitalId == hospitalId.Value);
        }

        return await q.OrderByDescending(t => t.ReportedAtUtc)
            .Select(t => new MaintenanceTicketDto
            {
                Id = t.Id,
                TicketNumber = t.TicketNumber,
                Title = t.Title,
                Priority = t.Priority,
                Status = t.Status,
                ReportedAtUtc = t.ReportedAtUtc,
                ResolutionNotes = t.ResolutionNotes
            }).ToListAsync(cancellationToken);
    }

    public async Task<MaintenanceTicketDto> CreateTicketAsync(CreateMaintenanceTicketRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateMaintenanceTicket", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateMaintenanceTicket", cancellationToken);

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            if (request.FacilityEquipmentId.HasValue)
            {
                var eq = await _dbContext.FacilityEquipments.FirstOrDefaultAsync(
                    e => e.Id == request.FacilityEquipmentId.Value && e.HospitalId == request.HospitalId, ct);
                if (eq != null) eq.Status = EquipmentStatus.UnderMaintenance;
            }

            var dateScope = _dateTime.UtcNow.ToString("yyyyMMdd");
            var ticketNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "FAC_TICKET_NO", $"{hospital.Code}-MNT-{dateScope}", dateScope, padWidth: 5, ct);

            var ticket = new MaintenanceTicket
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                FacilityEquipmentId = request.FacilityEquipmentId,
                TicketNumber = ticketNo,
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                Priority = request.Priority.Trim(),
                Status = MaintenanceTicketStatus.Open,
                ReportedAtUtc = _dateTime.UtcNow
            };

            _dbContext.MaintenanceTickets.Add(ticket);
            await _dbContext.SaveChangesAsync(ct);
            return ticket.Id;
        }, cancellationToken);

        return (await GetTicketsAsync(request.HospitalId, cancellationToken)).First(t => t.Id == id);
    }

    public async Task<MaintenanceTicketDto> ResolveTicketAsync(Guid ticketId, ResolveMaintenanceTicketRequest request, CancellationToken cancellationToken = default)
    {
        var ticket = await _dbContext.MaintenanceTickets.Include(t => t.FacilityEquipment)
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException("MaintenanceTicket", ticketId);

        await _tenantScope.EnsureHospitalAccessAsync(ticket.HospitalId, "ResolveMaintenanceTicket", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(ticket.HospitalId, ticket.BranchId, "ResolveMaintenanceTicket", cancellationToken);

        ticket.Status = MaintenanceTicketStatus.Resolved;
        ticket.ResolvedAtUtc = _dateTime.UtcNow;
        ticket.ResolutionNotes = request.ResolutionNotes.Trim();
        if (ticket.FacilityEquipment != null)
        {
            ticket.FacilityEquipment.Status = EquipmentStatus.Operational;
            ticket.FacilityEquipment.LastServiceDate = DateOnly.FromDateTime(_dateTime.UtcNow);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetTicketsAsync(ticket.HospitalId, cancellationToken)).First(t => t.Id == ticket.Id);
    }

    public async Task<IReadOnlyList<BiomedicalWasteLogDto>> GetWasteLogsAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.BiomedicalWasteLogs.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(w => allowed.Contains(w.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListBiomedicalWasteLogs", cancellationToken);
            q = q.Where(w => w.HospitalId == hospitalId.Value);
        }

        return await q.OrderByDescending(w => w.CollectionDateUtc)
            .Select(w => new BiomedicalWasteLogDto
            {
                Id = w.Id,
                ManifestNumber = w.ManifestNumber,
                WasteCategory = w.WasteCategory,
                WeightKg = w.WeightKg,
                CollectionDateUtc = w.CollectionDateUtc,
                DisposedByVendor = w.DisposedByVendor
            }).ToListAsync(cancellationToken);
    }

    public async Task<BiomedicalWasteLogDto> RecordWasteLogAsync(CreateBiomedicalWasteLogRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "RecordBiomedicalWaste", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "RecordBiomedicalWaste", cancellationToken);

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var dateScope = _dateTime.UtcNow.ToString("yyyyMMdd");
            var manifestNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "FAC_BMW_NO", $"{hospital.Code}-BMW-{dateScope}", dateScope, padWidth: 5, ct);

            var log = new BiomedicalWasteLog
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                ManifestNumber = manifestNo,
                WasteCategory = request.WasteCategory.Trim(),
                WeightKg = request.WeightKg,
                CollectionDateUtc = _dateTime.UtcNow,
                DisposedByVendor = request.DisposedByVendor.Trim(),
                Notes = request.Notes?.Trim()
            };

            _dbContext.BiomedicalWasteLogs.Add(log);
            await _dbContext.SaveChangesAsync(ct);
            return log.Id;
        }, cancellationToken);

        return (await GetWasteLogsAsync(request.HospitalId, cancellationToken)).First(w => w.Id == id);
    }
}
