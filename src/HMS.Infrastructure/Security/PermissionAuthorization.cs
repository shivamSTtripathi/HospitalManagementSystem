using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace HMS.Infrastructure.Security;

/// <summary>
/// Declarative authorization attribute enforcing granular database-driven permissions.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "HMS_PERM:";

    public HasPermissionAttribute(string permissionCode)
        : base($"{PolicyPrefix}{permissionCode}")
    {
        PermissionCode = permissionCode;
    }

    public string PermissionCode { get; }
}

public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string permissionCode)
    {
        PermissionCode = permissionCode;
    }

    public string PermissionCode { get; }
}

public sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : base(options)
    {
    }

    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(HasPermissionAttribute.PolicyPrefix, StringComparison.Ordinal))
        {
            var permissionCode = policyName[HasPermissionAttribute.PolicyPrefix.Length..];
            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(permissionCode))
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        return base.GetPolicyAsync(policyName);
    }
}

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionEvaluator _permissionEvaluator;
    private readonly IAuditService _auditService;

    public PermissionAuthorizationHandler(
        ICurrentUserService currentUser,
        IPermissionEvaluator permissionEvaluator,
        IAuditService auditService)
    {
        _currentUser = currentUser;
        _permissionEvaluator = permissionEvaluator;
        _auditService = auditService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (!_currentUser.IsAuthenticated || !_currentUser.UserGuidId.HasValue)
        {
            return;
        }

        var allowed = await _permissionEvaluator.HasPermissionAsync(
            _currentUser.UserGuidId.Value,
            requirement.PermissionCode,
            _currentUser.HospitalId);

        if (allowed)
        {
            context.Succeed(requirement);
            return;
        }

        await _auditService.LogAuditAsync(
            "Authorization",
            "PERMISSION_DENIED",
            "Permission",
            requirement.PermissionCode,
            $"Denied access requiring permission '{requirement.PermissionCode}'.",
            AuditActionStatus.Denied);
    }
}
