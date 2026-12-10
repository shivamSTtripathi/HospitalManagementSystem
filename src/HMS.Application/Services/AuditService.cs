using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services;

public sealed class AuditService : IAuditService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AuditService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task LogAuditAsync(
        string module,
        string action,
        string entityType,
        string? entityId,
        string description,
        AuditActionStatus status = AuditActionStatus.Success,
        Guid? hospitalId = null,
        Guid? branchId = null,
        string? oldValuesJson = null,
        string? newValuesJson = null,
        Guid? explicitActorUserId = null,
        string? explicitActorUserName = null,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditLog
        {
            ActorUserId = explicitActorUserId ?? _currentUser.UserGuidId,
            ActorUserName = explicitActorUserName ?? _currentUser.UserName,
            ActorRoles = _currentUser.Roles.Count > 0 ? string.Join(",", _currentUser.Roles) : null,
            HospitalId = hospitalId ?? _currentUser.HospitalId,
            BranchId = branchId ?? _currentUser.BranchId,
            Module = module.Trim(),
            Action = action.Trim(),
            EntityType = entityType.Trim(),
            EntityId = entityId,
            Description = description.Length > 1000 ? description[..1000] : description,
            Status = status,
            OldValuesJson = oldValuesJson,
            NewValuesJson = newValuesJson,
            IpAddress = _currentUser.IpAddress,
            TraceId = _currentUser.TraceId,
            CreatedAtUtc = _dateTimeProvider.UtcNow
        };

        _dbContext.AuditLogs.Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task LogAuthenticationAsync(
        AuthEventType eventType,
        bool isSuccess,
        Guid? userId = null,
        string? userNameAttempted = null,
        UserPortalType? portalType = null,
        string? failureReason = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuthenticationLog
        {
            UserId = userId,
            UserNameAttempted = userNameAttempted?.Trim(),
            EventType = eventType,
            PortalType = portalType,
            IsSuccess = isSuccess,
            FailureReason = failureReason is not null && failureReason.Length > 500
                ? failureReason[..500]
                : failureReason,
            IpAddress = ipAddress ?? _currentUser.IpAddress,
            UserAgent = userAgent ?? _currentUser.UserAgent,
            TraceId = _currentUser.TraceId,
            CreatedAtUtc = _dateTimeProvider.UtcNow
        };

        _dbContext.AuthenticationLogs.Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.AuditLogs.AsNoTracking();

        // Scope non-super-admins to their assigned hospitals only.
        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(a => a.HospitalId.HasValue && allowedHospitals.Contains(a.HospitalId.Value));
        }
        else if (query.HospitalId.HasValue)
        {
            q = q.Where(a => a.HospitalId == query.HospitalId.Value);
        }

        if (query.ActorUserId.HasValue)
            q = q.Where(a => a.ActorUserId == query.ActorUserId.Value);

        if (!string.IsNullOrWhiteSpace(query.Module))
        {
            var module = query.Module.Trim();
            q = q.Where(a => a.Module == module);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            q = q.Where(a => a.Action == action);
        }

        if (query.Status.HasValue)
            q = q.Where(a => a.Status == query.Status.Value);

        if (query.FromUtc.HasValue)
            q = q.Where(a => a.CreatedAtUtc >= query.FromUtc.Value);

        if (query.ToUtc.HasValue)
            q = q.Where(a => a.CreatedAtUtc <= query.ToUtc.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(a =>
                a.Description.Contains(term) ||
                a.Action.Contains(term) ||
                a.Module.Contains(term) ||
                (a.ActorUserName != null && a.ActorUserName.Contains(term)) ||
                (a.EntityId != null && a.EntityId.Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);

        q = query.SortBy?.ToLowerInvariant() switch
        {
            "module" => query.SortDescending ? q.OrderByDescending(a => a.Module) : q.OrderBy(a => a.Module),
            "action" => query.SortDescending ? q.OrderByDescending(a => a.Action) : q.OrderBy(a => a.Action),
            "status" => query.SortDescending ? q.OrderByDescending(a => a.Status) : q.OrderBy(a => a.Status),
            _ => query.SortDescending || string.IsNullOrWhiteSpace(query.SortBy)
                ? q.OrderByDescending(a => a.CreatedAtUtc).ThenByDescending(a => a.Id)
                : q.OrderBy(a => a.CreatedAtUtc).ThenBy(a => a.Id)
        };

        var items = await q
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AuditLogDto(
                a.Id,
                a.ActorUserId,
                a.ActorUserName,
                a.ActorRoles,
                a.HospitalId,
                a.BranchId,
                a.Module,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Description,
                a.Status,
                a.IpAddress,
                a.TraceId,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<PagedResult<AuthenticationLogDto>> GetAuthenticationLogsAsync(AuthLogQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.AuthenticationLogs.AsNoTracking();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            var scopedUserIds = _dbContext.UserHospitalAssignments
                .Where(h => h.IsActive && allowedHospitals.Contains(h.HospitalId))
                .Select(h => h.UserId);

            q = q.Where(a => a.UserId.HasValue && scopedUserIds.Contains(a.UserId.Value));
        }

        if (query.UserId.HasValue)
            q = q.Where(a => a.UserId == query.UserId.Value);

        if (query.EventType.HasValue)
            q = q.Where(a => a.EventType == query.EventType.Value);

        if (query.PortalType.HasValue)
            q = q.Where(a => a.PortalType == query.PortalType.Value);

        if (query.IsSuccess.HasValue)
            q = q.Where(a => a.IsSuccess == query.IsSuccess.Value);

        if (query.FromUtc.HasValue)
            q = q.Where(a => a.CreatedAtUtc >= query.FromUtc.Value);

        if (query.ToUtc.HasValue)
            q = q.Where(a => a.CreatedAtUtc <= query.ToUtc.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(a =>
                (a.UserNameAttempted != null && a.UserNameAttempted.Contains(term)) ||
                (a.FailureReason != null && a.FailureReason.Contains(term)) ||
                (a.IpAddress != null && a.IpAddress.Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AuthenticationLogDto(
                a.Id,
                a.UserId,
                a.UserNameAttempted,
                a.EventType,
                a.PortalType,
                a.IsSuccess,
                a.FailureReason,
                a.IpAddress,
                a.TraceId,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuthenticationLogDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }
}
