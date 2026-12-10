using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Constants;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Enums;
using HMS.Infrastructure.Persistence;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace HMS.Infrastructure.Services.Identity;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly HmsDbContext _dbContext;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IPermissionEvaluator _permissionEvaluator;
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IHostEnvironment _environment;

    public AuthService(
        UserManager<AppUser> userManager,
        HmsDbContext dbContext,
        IJwtTokenGenerator jwtTokenGenerator,
        IPermissionEvaluator permissionEvaluator,
        IAuditService auditService,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTimeProvider,
        IHostEnvironment environment)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _jwtTokenGenerator = jwtTokenGenerator;
        _permissionEvaluator = permissionEvaluator;
        _auditService = auditService;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
        _environment = environment;
    }

    public async Task<AuthTokenResponse> LoginAsync(
        LoginRequest request,
        UserPortalType expectedPortal,
        CancellationToken cancellationToken = default)
    {
        var (user, profile) = await AuthenticateCoreAsync(request, expectedPortal, cancellationToken);

        var (accessToken, accessExp) = _jwtTokenGenerator.GenerateAccessToken(
            user,
            profile.Roles,
            profile.Hospitals,
            profile.Branches,
            profile.Departments);

        var (rawRefresh, refreshHash, refreshExp) = _jwtTokenGenerator.GenerateRefreshToken();

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = refreshExp,
            CreatedAtUtc = _dateTimeProvider.UtcNow,
            CreatedByIp = _currentUser.IpAddress,
            UserAgent = _currentUser.UserAgent
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthTokenResponse(accessToken, accessExp, rawRefresh, refreshExp, "Bearer", profile);
    }

    public async Task<AuthUserProfileDto> ValidateCookieLoginAsync(
        LoginRequest request,
        UserPortalType expectedPortal,
        CancellationToken cancellationToken = default)
    {
        var (_, profile) = await AuthenticateCoreAsync(request, expectedPortal, cancellationToken);
        return profile;
    }

    public async Task<AuthTokenResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new UnauthorizedAppException("Refresh token is required.");
        }

        var tokenHash = _jwtTokenGenerator.HashToken(request.RefreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.TokenRevoked,
                false,
                failureReason: "Unknown refresh token presented.",
                cancellationToken: cancellationToken);
            throw new UnauthorizedAppException("Invalid refresh token.");
        }

        var utcNow = _dateTimeProvider.UtcNow;

        if (existingToken.RevokedAtUtc.HasValue)
        {
            // Reuse detection: revoke entire token family immediately.
            var familyTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.FamilyId == existingToken.FamilyId && rt.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var ft in familyTokens)
            {
                ft.RevokedAtUtc = utcNow;
                ft.RevokedByIp = _currentUser.IpAddress;
                ft.RevokedReason = "Token reuse detected; family revoked.";
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAuthenticationAsync(
                AuthEventType.TokenReuseDetected,
                false,
                existingToken.UserId,
                existingToken.User.UserName,
                existingToken.User.UserCategory,
                "Revoked refresh token reuse detected.",
                cancellationToken: cancellationToken);

            throw new UnauthorizedAppException("Security alert: refresh token reuse detected. Please log in again.");
        }

        if (existingToken.ExpiresAtUtc <= utcNow)
        {
            throw new UnauthorizedAppException("Refresh token has expired.");
        }

        var user = existingToken.User;
        if (!user.IsActive || user.IsDeleted || await _userManager.IsLockedOutAsync(user))
        {
            throw new UnauthorizedAppException("User account is inactive or locked.");
        }

        var (rawNew, newHash, newExp) = _jwtTokenGenerator.GenerateRefreshToken();

        existingToken.RevokedAtUtc = utcNow;
        existingToken.RevokedByIp = _currentUser.IpAddress;
        existingToken.ReplacedByTokenHash = newHash;
        existingToken.RevokedReason = "Rotated";

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newHash,
            FamilyId = existingToken.FamilyId,
            ExpiresAtUtc = newExp,
            CreatedAtUtc = utcNow,
            CreatedByIp = _currentUser.IpAddress,
            UserAgent = _currentUser.UserAgent
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var profile = await BuildUserProfileAsync(user, cancellationToken);
        var (accessToken, accessExp) = _jwtTokenGenerator.GenerateAccessToken(
            user,
            profile.Roles,
            profile.Hospitals,
            profile.Branches,
            profile.Departments);

        await _auditService.LogAuthenticationAsync(
            AuthEventType.TokenRefreshed,
            true,
            user.Id,
            user.UserName,
            user.UserCategory,
            cancellationToken: cancellationToken);

        return new AuthTokenResponse(accessToken, accessExp, rawNew, newExp, "Bearer", profile);
    }

    public async Task RevokeTokenAsync(RevokeTokenRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationAppException(["Refresh token is required."]);
        }

        var hash = _jwtTokenGenerator.HashToken(request.RefreshToken);
        var token = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == hash, cancellationToken);

        if (token is null)
        {
            throw new NotFoundException("Refresh token was not found.");
        }

        if (_currentUser.UserGuidId.HasValue && token.UserId != _currentUser.UserGuidId.Value && !_currentUser.IsSuperAdmin)
        {
            throw new ForbiddenException("Cannot revoke another user's refresh token.");
        }

        if (!token.RevokedAtUtc.HasValue)
        {
            token.RevokedAtUtc = _dateTimeProvider.UtcNow;
            token.RevokedByIp = _currentUser.IpAddress;
            token.RevokedReason = request.Reason ?? "Revoked by user";
            await _dbContext.SaveChangesAsync(cancellationToken);

            await _auditService.LogAuthenticationAsync(
                AuthEventType.TokenRevoked,
                true,
                token.UserId,
                _currentUser.UserName,
                cancellationToken: cancellationToken);
        }
    }

    public async Task LogoutAsync(string? refreshToken = null, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = _jwtTokenGenerator.HashToken(refreshToken);
            var token = await _dbContext.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash, cancellationToken);
            if (token is not null && !token.RevokedAtUtc.HasValue)
            {
                token.RevokedAtUtc = _dateTimeProvider.UtcNow;
                token.RevokedByIp = _currentUser.IpAddress;
                token.RevokedReason = "User logout";
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        await _auditService.LogAuthenticationAsync(
            AuthEventType.Logout,
            true,
            _currentUser.UserGuidId,
            _currentUser.UserName,
            cancellationToken: cancellationToken);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null || user.IsDeleted)
            throw new NotFoundException("User", userId);

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.PasswordChanged,
                false,
                user.Id,
                user.UserName,
                user.UserCategory,
                "Password change failed validation.",
                cancellationToken: cancellationToken);

            throw new ValidationAppException(result.Errors.Select(e => e.Description));
        }

        user.MustChangePassword = false;
        await _userManager.UpdateAsync(user);
        await RevokeAllActiveRefreshTokensAsync(user.Id, "Password changed", cancellationToken);

        await _auditService.LogAuthenticationAsync(
            AuthEventType.PasswordChanged,
            true,
            user.Id,
            user.UserName,
            user.UserCategory,
            cancellationToken: cancellationToken);

        await _auditService.LogAuditAsync(
            "Auth",
            "PASSWORD_CHANGED",
            "User",
            user.Id.ToString(),
            $"User '{user.UserName}' changed their password.",
            cancellationToken: cancellationToken);
    }

    public async Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        string? devToken = null;

        if (user is not null && user.IsActive && !user.IsDeleted)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            await _auditService.LogAuthenticationAsync(
                AuthEventType.PasswordResetRequested,
                true,
                user.Id,
                user.UserName,
                user.UserCategory,
                cancellationToken: cancellationToken);

            if (_environment.IsDevelopment())
            {
                devToken = token;
            }
        }
        else
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.PasswordResetRequested,
                false,
                userNameAttempted: request.Email.Trim(),
                failureReason: "Email not matched or account inactive.",
                cancellationToken: cancellationToken);
        }

        return new ForgotPasswordResponse(
            "If an active account matches that email address, password reset instructions have been generated.",
            devToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.IsDeleted || !user.IsActive)
        {
            throw new ValidationAppException(["Invalid password reset request."]);
        }

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.PasswordResetCompleted,
                false,
                user.Id,
                user.UserName,
                user.UserCategory,
                "Invalid or expired reset token.",
                cancellationToken: cancellationToken);

            throw new ValidationAppException(result.Errors.Select(e => e.Description));
        }

        user.MustChangePassword = false;
        await _userManager.UpdateAsync(user);
        await RevokeAllActiveRefreshTokensAsync(user.Id, "Password reset completed", cancellationToken);

        await _auditService.LogAuthenticationAsync(
            AuthEventType.PasswordResetCompleted,
            true,
            user.Id,
            user.UserName,
            user.UserCategory,
            cancellationToken: cancellationToken);
    }

    public async Task<AuthUserProfileDto> GetCurrentUserProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null || user.IsDeleted || !user.IsActive)
            throw new UnauthorizedAppException("Account is unavailable or inactive.");

        return await BuildUserProfileAsync(user, cancellationToken);
    }

    private async Task<(AppUser User, AuthUserProfileDto Profile)> AuthenticateCoreAsync(
        LoginRequest request,
        UserPortalType expectedPortal,
        CancellationToken cancellationToken)
    {
        var identifier = request.Identifier.Trim();
        var user = await _userManager.FindByNameAsync(identifier)
                   ?? await _userManager.FindByEmailAsync(identifier);

        if (user is null || user.IsDeleted)
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.LoginFailed,
                false,
                userNameAttempted: identifier,
                portalType: expectedPortal,
                failureReason: "User not found.",
                cancellationToken: cancellationToken);
            throw new UnauthorizedAppException("Invalid username/email or password.");
        }

        if (!user.IsActive)
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.LoginFailed,
                false,
                user.Id,
                user.UserName,
                expectedPortal,
                "Account is deactivated.",
                cancellationToken: cancellationToken);
            throw new UnauthorizedAppException("Your account is deactivated. Please contact an administrator.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.AccountLocked,
                false,
                user.Id,
                user.UserName,
                expectedPortal,
                "Account is currently locked out.",
                cancellationToken: cancellationToken);
            throw new UnauthorizedAppException("Account is locked due to repeated failed login attempts. Try again later.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);
            var isNowLocked = await _userManager.IsLockedOutAsync(user);

            await _auditService.LogAuthenticationAsync(
                isNowLocked ? AuthEventType.AccountLocked : AuthEventType.LoginFailed,
                false,
                user.Id,
                user.UserName,
                expectedPortal,
                isNowLocked ? "Invalid password triggered account lockout." : "Invalid password.",
                cancellationToken: cancellationToken);

            throw new UnauthorizedAppException(isNowLocked
                ? "Account has been locked due to multiple failed login attempts."
                : "Invalid username/email or password.");
        }

        var profile = await BuildUserProfileAsync(user, cancellationToken);

        // Enforce portal-level role verification strictly from DB roles (never trust client-selected role).
        if (!IsAuthorizedForPortal(expectedPortal, profile.Roles, profile.Hospitals))
        {
            await _auditService.LogAuthenticationAsync(
                AuthEventType.UnauthorizedPortalAttempt,
                false,
                user.Id,
                user.UserName,
                expectedPortal,
                $"User roles [{string.Join(", ", profile.Roles)}] are not permitted for portal '{expectedPortal}'.",
                cancellationToken: cancellationToken);

            await _auditService.LogAuditAsync(
                "Auth",
                "UNAUTHORIZED_PORTAL_ACCESS",
                "User",
                user.Id.ToString(),
                $"Blocked login to '{expectedPortal}' portal for user '{user.UserName}'.",
                AuditActionStatus.Denied,
                explicitActorUserId: user.Id,
                explicitActorUserName: user.UserName,
                cancellationToken: cancellationToken);

            throw new ForbiddenException($"You are not authorized to access the {expectedPortal} login portal.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAtUtc = _dateTimeProvider.UtcNow;
        user.LastLoginIp = _currentUser.IpAddress;
        await _userManager.UpdateAsync(user);

        await _auditService.LogAuthenticationAsync(
            AuthEventType.LoginSuccess,
            true,
            user.Id,
            user.UserName,
            expectedPortal,
            cancellationToken: cancellationToken);

        return (user, profile);
    }

    private static bool IsAuthorizedForPortal(
        UserPortalType expectedPortal,
        IReadOnlyCollection<string> dbRoles,
        IReadOnlyCollection<UserHospitalScopeDto> hospitals)
    {
        if (dbRoles.Count == 0)
            return false;

        var hasActiveHospital = hospitals.Any(h => h.IsActive);

        return expectedPortal switch
        {
            UserPortalType.SuperAdmin =>
                dbRoles.Any(r => SystemRoleCatalog.SuperAdminPortalRoles.Contains(r)),
            UserPortalType.HospitalAdmin =>
                hasActiveHospital && dbRoles.Any(r => SystemRoleCatalog.HospitalAdminPortalRoles.Contains(r)),
            UserPortalType.Staff =>
                hasActiveHospital && dbRoles.Any(r =>
                    !SystemRoleCatalog.SuperAdminPortalRoles.Contains(r) &&
                    !SystemRoleCatalog.PatientPortalRoles.Contains(r)),
            UserPortalType.Patient =>
                dbRoles.Any(r => SystemRoleCatalog.PatientPortalRoles.Contains(r)),
            _ => false
        };
    }

    private async Task<AuthUserProfileDto> BuildUserProfileAsync(AppUser user, CancellationToken cancellationToken)
    {
        var roles = await _dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == user.Id && !ur.Role.IsDeleted)
            .Select(ur => ur.Role.Name ?? string.Empty)
            .OrderBy(n => n)
            .ToListAsync(cancellationToken);

        var hospitals = await _dbContext.UserHospitalAssignments
            .AsNoTracking()
            .Where(h => h.UserId == user.Id && h.IsActive)
            .OrderByDescending(h => h.IsPrimary)
            .Select(h => new UserHospitalScopeDto(h.HospitalId, h.HospitalCode, h.HospitalName, h.IsPrimary, h.IsActive))
            .ToListAsync(cancellationToken);

        var branches = await _dbContext.UserBranchAssignments
            .AsNoTracking()
            .Where(b => b.UserId == user.Id && b.IsActive)
            .OrderByDescending(b => b.IsPrimary)
            .Select(b => new UserBranchScopeDto(b.HospitalId, b.BranchId, b.BranchCode, b.BranchName, b.IsPrimary, b.IsActive))
            .ToListAsync(cancellationToken);

        var departments = await _dbContext.UserDepartmentAssignments
            .AsNoTracking()
            .Where(d => d.UserId == user.Id && d.IsActive)
            .OrderByDescending(d => d.IsPrimary)
            .Select(d => new UserDepartmentScopeDto(d.HospitalId, d.BranchId, d.DepartmentId, d.DepartmentCode, d.DepartmentName, d.IsPrimary, d.IsActive))
            .ToListAsync(cancellationToken);

        var primaryHospitalId = hospitals.FirstOrDefault(h => h.IsPrimary)?.HospitalId ?? hospitals.FirstOrDefault()?.HospitalId;
        var permissions = await _permissionEvaluator.GetEffectivePermissionsAsync(user.Id, primaryHospitalId, cancellationToken);

        return new AuthUserProfileDto(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.FullName,
            user.EmployeeCode,
            user.UserCategory,
            user.MustChangePassword,
            user.LastLoginAtUtc,
            roles,
            permissions,
            hospitals,
            branches,
            departments);
    }

    private async Task RevokeAllActiveRefreshTokensAsync(Guid userId, string reason, CancellationToken cancellationToken)
    {
        var utcNow = _dateTimeProvider.UtcNow;
        var activeTokens = await _dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = utcNow;
            token.RevokedByIp = _currentUser.IpAddress;
            token.RevokedReason = reason;
        }

        if (activeTokens.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
