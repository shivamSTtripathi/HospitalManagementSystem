using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services;

public interface ISystemSettingService
{
    Task<PagedResult<SystemSettingDto>> GetPagedAsync(PagedRequest request, string? category = null, CancellationToken cancellationToken = default);
    Task<SystemSettingDto> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task<SystemSettingDto> CreateAsync(CreateSystemSettingRequest request, CancellationToken cancellationToken = default);
    Task<SystemSettingDto> UpdateByKeyAsync(string key, UpdateSystemSettingRequest request, CancellationToken cancellationToken = default);
}

public sealed class SystemSettingService : ISystemSettingService
{
    private readonly IApplicationDbContext _dbContext;

    public SystemSettingService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<SystemSettingDto>> GetPagedAsync(
        PagedRequest request,
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SystemSettings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim();
            query = query.Where(s => s.Category == normalizedCategory);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(s =>
                s.Key.Contains(term) ||
                s.Category.Contains(term) ||
                (s.Description != null && s.Description.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "category" => request.SortDescending ? query.OrderByDescending(s => s.Category) : query.OrderBy(s => s.Category),
            "updatedatutc" => request.SortDescending ? query.OrderByDescending(s => s.UpdatedAtUtc) : query.OrderBy(s => s.UpdatedAtUtc),
            _ => request.SortDescending ? query.OrderByDescending(s => s.Key) : query.OrderBy(s => s.Key)
        };

        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(s => ToDto(s))
            .ToListAsync(cancellationToken);

        return new PagedResult<SystemSettingDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<SystemSettingDto> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        var normalizedKey = key.Trim();
        var entity = await _dbContext.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == normalizedKey, cancellationToken);

        if (entity is null)
            throw new NotFoundException("SystemSetting", normalizedKey);

        return ToDto(entity);
    }

    public async Task<SystemSettingDto> CreateAsync(CreateSystemSettingRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedKey = request.Key.Trim();
        var exists = await _dbContext.SystemSettings
            .AnyAsync(s => s.Key == normalizedKey, cancellationToken);

        if (exists)
            throw new ConflictException($"System setting '{normalizedKey}' already exists.", "DUPLICATE_SETTING_KEY");

        var entity = new SystemSetting(
            normalizedKey,
            request.Value,
            request.Category,
            request.DataType,
            request.Description,
            request.IsSensitive,
            request.IsEditable);

        _dbContext.SystemSettings.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ToDto(entity);
    }

    public async Task<SystemSettingDto> UpdateByKeyAsync(string key, UpdateSystemSettingRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedKey = key.Trim();
        var entity = await _dbContext.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == normalizedKey, cancellationToken);

        if (entity is null)
            throw new NotFoundException("SystemSetting", normalizedKey);

        entity.UpdateValue(request.Value, request.Description);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ToDto(entity);
    }

    private static SystemSettingDto ToDto(SystemSetting s) =>
        new(
            s.Id,
            s.Key,
            s.IsSensitive ? "********" : s.Value,
            s.Category,
            s.DataType,
            s.Description,
            s.IsSensitive,
            s.IsEditable,
            s.UpdatedAtUtc ?? s.CreatedAtUtc);
}
