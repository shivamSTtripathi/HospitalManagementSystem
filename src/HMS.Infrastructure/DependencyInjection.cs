using HMS.Application.Interfaces;
using HMS.Domain.Entities.Identity;
using HMS.Infrastructure.Persistence;
using HMS.Infrastructure.Security;
using HMS.Infrastructure.Services;
using HMS.Infrastructure.Services.Diagnostics;
using HMS.Infrastructure.Services.Identity;
using HMS.Infrastructure.Services.Phase3;
using HMS.Infrastructure.Services.Phase4;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:DefaultConnection' is not configured. " +
                "Provide it in appsettings.Development.json or environment configuration.");
        }

        services.AddHttpContextAccessor();

        services.AddDbContext<HmsDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(HmsDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            });
        });

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<HmsDbContext>()
            .AddSignInManager<SignInManager<AppUser>>()
            .AddDefaultTokenProviders();

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<HmsDbContext>());
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IErrorLogService, ErrorLogService>();
        services.AddScoped<IDatabaseHealthService, DatabaseHealthService>();

        services.AddScoped<IJwtTokenGenerator, JwtTokenService>();
        services.AddScoped<IPermissionEvaluator, PermissionEvaluator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<ISuperAdminProvisioningService, SuperAdminProvisioningService>();
        services.AddScoped<INumberSequenceService, NumberSequenceService>();
        services.AddScoped<ITransactionExecutor, HmsTransactionExecutor>();
        services.AddScoped<IPacsDicomAdapter, DefaultPacsDicomAdapter>();
        services.TryAddScoped<IOpdQueueNotifier, NullOpdQueueNotifier>();

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddHealthChecks()
            .AddDbContextCheck<HmsDbContext>("sqlserver-hms");

        return services;
    }
}
