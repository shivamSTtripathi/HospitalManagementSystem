using System.Diagnostics;
using System.Security.Claims;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities;
using HMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HMS.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public Guid? UserGuidId => Guid.TryParse(UserId, out var id) ? id : null;

    public string? UserName => User?.Identity?.Name ?? User?.FindFirstValue("unique_name");

    public Guid? HospitalId => ParseGuidClaim("hospital_id");

    public Guid? BranchId => ParseGuidClaim("branch_id");

    public Guid? DepartmentId => ParseGuidClaim("department_id");

    public IReadOnlyCollection<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        ?? [];

    public IReadOnlyCollection<Guid> AssignedHospitalIds => ParseGuidClaims("assigned_hospital_id", "hospital_id");

    public IReadOnlyCollection<Guid> AssignedBranchIds => ParseGuidClaims("assigned_branch_id", "branch_id");

    public IReadOnlyCollection<Guid> AssignedDepartmentIds => ParseGuidClaims("assigned_department_id", "department_id");

    public bool IsSuperAdmin =>
        User?.FindFirstValue("is_super_admin") == "true" ||
        Roles.Any(r => r.Equals("Super Administrator", StringComparison.OrdinalIgnoreCase));

    public string? IpAddress => _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent => _httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();

    public string? TraceId => _httpContextAccessor.HttpContext?.TraceIdentifier;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    private Guid? ParseGuidClaim(string claimType)
    {
        var raw = User?.FindFirstValue(claimType);
        return Guid.TryParse(raw, out var value) ? value : null;
    }

    private IReadOnlyCollection<Guid> ParseGuidClaims(params string[] claimTypes)
    {
        if (User is null)
            return [];

        var results = new HashSet<Guid>();
        foreach (var type in claimTypes)
        {
            foreach (var claim in User.FindAll(type))
            {
                if (Guid.TryParse(claim.Value, out var id))
                {
                    results.Add(id);
                }
            }
        }

        return results;
    }
}

public sealed class ErrorLogService : IErrorLogService
{
    private readonly HmsDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ErrorLogService> _logger;

    public ErrorLogService(
        HmsDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        ILogger<ErrorLogService> logger)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task LogAsync(
        string traceId,
        string? requestPath,
        string? httpMethod,
        int statusCode,
        Exception exception,
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entry = new ErrorLog
            {
                TraceId = traceId,
                RequestPath = requestPath?[..Math.Min(requestPath.Length, 512)],
                HttpMethod = httpMethod?[..Math.Min(httpMethod.Length, 16)],
                StatusCode = statusCode,
                ExceptionType = exception.GetType().FullName ?? exception.GetType().Name,
                Message = exception.Message.Length > 2000 ? exception.Message[..2000] : exception.Message,
                StackTrace = exception.StackTrace,
                UserId = userId,
                IpAddress = ipAddress,
                CreatedAtUtc = _dateTimeProvider.UtcNow
            };

            _dbContext.ErrorLogs.Add(entry);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception loggingException)
        {
            _logger.LogError(loggingException, "Failed to persist ErrorLog entry for TraceId {TraceId}", traceId);
        }
    }
}

public sealed class DatabaseHealthService : IDatabaseHealthService
{
    private readonly HmsDbContext _dbContext;

    public DatabaseHealthService(HmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DatabaseHealthDto> CheckAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
            {
                stopwatch.Stop();
                return new DatabaseHealthDto(false, string.Empty, string.Empty, 0, 0, stopwatch.ElapsedMilliseconds, "Unable to connect to SQL Server database.");
            }

            var connection = _dbContext.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken);
            }

            var dbName = connection.Database;
            var serverVersion = connection.ServerVersion;
            var applied = (await _dbContext.Database.GetAppliedMigrationsAsync(cancellationToken)).Count();
            var pending = (await _dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).Count();

            stopwatch.Stop();
            return new DatabaseHealthDto(true, dbName, serverVersion, applied, pending, stopwatch.ElapsedMilliseconds, null);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new DatabaseHealthDto(false, string.Empty, string.Empty, 0, 0, stopwatch.ElapsedMilliseconds, ex.Message);
        }
    }
}
