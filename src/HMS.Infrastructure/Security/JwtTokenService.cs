using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Constants;
using HMS.Domain.Entities.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HMS.Infrastructure.Security;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(
        AppUser user,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<UserHospitalScopeDto> hospitals,
        IReadOnlyCollection<UserBranchScopeDto> branches,
        IReadOnlyCollection<UserDepartmentScopeDto> departments);

    (string RawToken, string TokenHash, DateTime ExpiresAtUtc) GenerateRefreshToken();
    string HashToken(string rawToken);
}

public sealed class JwtTokenService : IJwtTokenGenerator
{
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _dateTimeProvider;

    public JwtTokenService(IOptions<JwtOptions> options, IDateTimeProvider dateTimeProvider)
    {
        _options = options.Value;
        _dateTimeProvider = dateTimeProvider;
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(
        AppUser user,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<UserHospitalScopeDto> hospitals,
        IReadOnlyCollection<UserBranchScopeDto> branches,
        IReadOnlyCollection<UserDepartmentScopeDto> departments)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey) || Encoding.UTF8.GetByteCount(_options.SigningKey) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey is not configured or is shorter than 32 bytes. Configure a strong key via user secrets or environment configuration.");
        }

        var utcNow = _dateTimeProvider.UtcNow;
        var expiresAt = utcNow.AddMinutes(_options.AccessTokenMinutes > 0 ? _options.AccessTokenMinutes : 15);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName ?? string.Empty),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new("full_name", user.FullName),
            new("portal_type", user.UserCategory.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
            if (SystemRoleCatalog.SuperAdminPortalRoles.Contains(role) &&
                role.Equals("Super Administrator", StringComparison.OrdinalIgnoreCase))
            {
                claims.Add(new Claim("is_super_admin", "true"));
            }
        }

        var activeHospitals = hospitals.Where(h => h.IsActive).ToList();
        var primaryHospital = activeHospitals.FirstOrDefault(h => h.IsPrimary) ?? activeHospitals.FirstOrDefault();
        if (primaryHospital is not null)
        {
            claims.Add(new Claim("hospital_id", primaryHospital.HospitalId.ToString()));
        }
        foreach (var h in activeHospitals)
        {
            claims.Add(new Claim("assigned_hospital_id", h.HospitalId.ToString()));
        }

        var activeBranches = branches.Where(b => b.IsActive).ToList();
        var primaryBranch = activeBranches.FirstOrDefault(b => b.IsPrimary) ?? activeBranches.FirstOrDefault();
        if (primaryBranch is not null)
        {
            claims.Add(new Claim("branch_id", primaryBranch.BranchId.ToString()));
        }
        foreach (var b in activeBranches)
        {
            claims.Add(new Claim("assigned_branch_id", b.BranchId.ToString()));
        }

        var activeDepartments = departments.Where(d => d.IsActive).ToList();
        var primaryDepartment = activeDepartments.FirstOrDefault(d => d.IsPrimary) ?? activeDepartments.FirstOrDefault();
        if (primaryDepartment is not null)
        {
            claims.Add(new Claim("department_id", primaryDepartment.DepartmentId.ToString()));
        }
        foreach (var d in activeDepartments)
        {
            claims.Add(new Claim("assigned_department_id", d.DepartmentId.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: utcNow,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expiresAt);
    }

    public (string RawToken, string TokenHash, DateTime ExpiresAtUtc) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var rawToken = WebEncoders.Base64UrlEncode(bytes);
        var hash = HashToken(rawToken);
        var expiresAt = _dateTimeProvider.UtcNow.AddDays(_options.RefreshTokenDays > 0 ? _options.RefreshTokenDays : 7);
        return (rawToken, hash, expiresAt);
    }

    public string HashToken(string rawToken)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hash);
    }
}
