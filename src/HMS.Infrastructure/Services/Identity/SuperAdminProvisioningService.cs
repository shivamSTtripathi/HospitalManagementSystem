using HMS.Application.Common.Exceptions;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Enums;
using HMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HMS.Infrastructure.Services.Identity;

/// <summary>
/// Controlled one-time provisioning service for creating the initial Super Administrator account.
/// Rejects execution if any Super Administrator already exists in the database.
/// </summary>
public sealed class SuperAdminProvisioningService : ISuperAdminProvisioningService
{
    private readonly HmsDbContext _dbContext;
    private readonly UserManager<AppUser> _userManager;
    private readonly IAuditService _auditService;

    public SuperAdminProvisioningService(
        HmsDbContext dbContext,
        UserManager<AppUser> userManager,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _auditService = auditService;
    }

    public async Task<Guid> ProvisionInitialSuperAdminAsync(
        string userName,
        string email,
        string fullName,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationAppException(["Username, email, and a strong password are required."]);
        }

        var superAdminRole = await _dbContext.Roles
            .FirstOrDefaultAsync(r => r.NormalizedName == "SUPER ADMINISTRATOR", cancellationToken);

        if (superAdminRole is null)
        {
            throw new InvalidOperationException("Mandatory role 'Super Administrator' is missing. Ensure RBAC seeding has run.");
        }

        var existingSuperAdminExists = await _dbContext.UserRoles
            .AnyAsync(ur => ur.RoleId == superAdminRole.Id && !ur.User.IsDeleted, cancellationToken);

        if (existingSuperAdminExists)
        {
            await _auditService.LogAuditAsync(
                "Security",
                "SUPER_ADMIN_PROVISION_BLOCKED",
                "User",
                null,
                "Blocked repeated initial Super Administrator provisioning attempt because one already exists.",
                AuditActionStatus.Denied,
                cancellationToken: cancellationToken);

            throw new ConflictException(
                "Initial Super Administrator already exists. One-time provisioning is permanently disabled.",
                "SUPER_ADMIN_ALREADY_PROVISIONED");
        }

        var user = new AppUser
        {
            UserName = userName.Trim(),
            Email = email.Trim(),
            FullName = string.IsNullOrWhiteSpace(fullName) ? "Platform Super Administrator" : fullName.Trim(),
            UserCategory = UserPortalType.SuperAdmin,
            IsActive = true,
            EmailConfirmed = true,
            LockoutEnabled = true,
            MustChangePassword = false
        };

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new ValidationAppException(createResult.Errors.Select(e => e.Description));
            }

            _dbContext.UserRoles.Add(new AppUserRole
            {
                UserId = user.Id,
                RoleId = superAdminRole.Id,
                AssignedAtUtc = DateTime.UtcNow,
                AssignedBy = "one-time-provisioning"
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });

        await _auditService.LogAuditAsync(
            "Security",
            "SUPER_ADMIN_PROVISIONED",
            "User",
            user.Id.ToString(),
            $"Initial Super Administrator '{user.UserName}' provisioned via controlled one-time setup.",
            AuditActionStatus.Success,
            explicitActorUserId: user.Id,
            explicitActorUserName: user.UserName,
            cancellationToken: cancellationToken);

        return user.Id;
    }
}
