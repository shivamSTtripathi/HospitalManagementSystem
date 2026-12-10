using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services;

public interface IFeatureFlagService
{
    Task<IReadOnlyList<FeatureFlagDto>> GetAllAsync(CancellationToken cancellationToken = default);
}

public sealed class FeatureFlagService : IFeatureFlagService
{
    private readonly IApplicationDbContext _dbContext;

    public FeatureFlagService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FeatureFlagDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.FeatureFlags
            .AsNoTracking()
            .OrderBy(f => f.Code)
            .Select(f => new FeatureFlagDto(f.Id, f.Code, f.Name, f.IsEnabled, f.Scope, f.Description))
            .ToListAsync(cancellationToken);
    }
}
