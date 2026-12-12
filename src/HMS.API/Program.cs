using System.Text;
using System.Text.Json;
using HMS.API.Extensions;
using HMS.API.Middleware;
using HMS.Application;
using HMS.Application.Common.Exceptions;
using HMS.Application.Interfaces;
using HMS.Infrastructure;
using HMS.Infrastructure.Persistence;
using HMS.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddHmsApiVersioning();
builder.Services.AddHmsJwtAuthentication(builder.Configuration);
builder.Services.AddHmsSwagger();

var app = builder.Build();

// Controlled one-time initial Super Administrator provisioning CLI mode:
// dotnet run --project src\HMS.API -- --provision-super-admin
if (args.Contains("--provision-super-admin", StringComparer.OrdinalIgnoreCase))
{
    await RunInitialSuperAdminProvisioningAsync(app.Services);
    return;
}

// Development-only idempotent operational sample data CLI mode:
// dotnet run --project src\HMS.API -- --seed-dev-data
if (args.Contains("--seed-dev-data", StringComparer.OrdinalIgnoreCase))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.Error.WriteLine("ERROR: --seed-dev-data is strictly restricted to the Development environment.");
        Environment.ExitCode = 1;
        return;
    }

    using var seedScope = app.Services.CreateScope();
    var seedLogger = seedScope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var seedDbContext = seedScope.ServiceProvider.GetRequiredService<HmsDbContext>();

    await PlatformFoundationSeeder.SeedAsync(seedDbContext, seedLogger);
    await RbacSeeder.SeedAsync(seedDbContext, seedLogger);
    await MasterDataSeeder.SeedAsync(seedDbContext, seedLogger);
    await DevelopmentSampleDataSeeder.SeedAsync(seedDbContext, app.Environment, seedLogger);
    Console.WriteLine("Development sample data seeded successfully across Phases 1-9.");
    return;
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "HMS API v1");
        options.RoutePrefix = "swagger";
    });
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                durationMs = e.Value.Duration.TotalMilliseconds,
                description = e.Value.Description
            })
        };
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

if (app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>("Platform:SeedFoundationDefaultsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var dbContext = scope.ServiceProvider.GetRequiredService<HmsDbContext>();

    if (await dbContext.Database.CanConnectAsync())
    {
        await PlatformFoundationSeeder.SeedAsync(dbContext, logger);
        await RbacSeeder.SeedAsync(dbContext, logger);
        await MasterDataSeeder.SeedAsync(dbContext, logger);
    }
    else
    {
        logger.LogWarning("Skipping startup foundation seeding because the HMS database could not be reached.");
    }
}

app.Run();

static async Task RunInitialSuperAdminProvisioningAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var dbContext = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
    var provisioningService = scope.ServiceProvider.GetRequiredService<ISuperAdminProvisioningService>();

    await PlatformFoundationSeeder.SeedAsync(dbContext, logger);
    await RbacSeeder.SeedAsync(dbContext, logger);

    var userName = Environment.GetEnvironmentVariable("HMS_INIT_SUPERADMIN_USERNAME");
    var email = Environment.GetEnvironmentVariable("HMS_INIT_SUPERADMIN_EMAIL");
    var fullName = Environment.GetEnvironmentVariable("HMS_INIT_SUPERADMIN_FULLNAME");
    var password = Environment.GetEnvironmentVariable("HMS_INIT_SUPERADMIN_PASSWORD");

    while (true)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            Console.Write("Initial Super Administrator Username (letters, digits, '.', '-', '_', '@', '+' - no spaces): ");
            userName = Console.ReadLine()?.Trim() ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            Console.Write("Initial Super Administrator Email: ");
            email = Console.ReadLine()?.Trim() ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            Console.Write("Initial Super Administrator Full Name: ");
            fullName = Console.ReadLine()?.Trim() ?? "Platform Super Administrator";
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            Console.Write("Initial Super Administrator Password (min 10 chars, upper/lower/digit/symbol): ");
            password = ReadMaskedPassword();
            Console.WriteLine();
        }

        try
        {
            var userId = await provisioningService.ProvisionInitialSuperAdminAsync(userName, email, fullName, password);
            Console.WriteLine($"Initial Super Administrator provisioned successfully. UserId={userId}");
            return;
        }
        catch (ValidationAppException ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Provisioning validation failed:");
            foreach (var err in ex.Errors)
            {
                Console.WriteLine($"  - {err}");
            }
            Console.ResetColor();

            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HMS_INIT_SUPERADMIN_PASSWORD")))
                throw;

            userName = null;
            email = null;
            fullName = null;
            password = null;
            Console.WriteLine("Please try again.\n");
        }
        catch (AppException ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Provisioning failed: {ex.Message}");
            Console.ResetColor();
            throw;
        }
    }
}

static string ReadMaskedPassword()
{
    var sb = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
            break;
        if (key.Key == ConsoleKey.Backspace && sb.Length > 0)
        {
            sb.Remove(sb.Length - 1, 1);
            Console.Write("\b \b");
        }
        else if (!char.IsControl(key.KeyChar))
        {
            sb.Append(key.KeyChar);
            Console.Write('*');
        }
    }
    return sb.ToString();
}

public partial class Program { }
