using HMS.Application.Interfaces;
using HMS.Infrastructure.Persistence;
using HMS.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HMS.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class HmsIntegrationCollection : ICollectionFixture<IsolatedHmsWebApplicationFactory>
{
    public const string Name = "HmsIsolatedDbCollection";
}

/// <summary>
/// Hosts HMS.API against an isolated temporary LocalDB database (HMS_Test_*)
/// so mutating/auth/clinical tests never touch the user's HMS database.
/// </summary>
public sealed class IsolatedHmsWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public string TestDatabaseName { get; } = $"HMS_Test_{Guid.NewGuid():N}";
    public string TestConnectionString =>
        $"Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog={TestDatabaseName};Integrated Security=True;Persist Security Info=False;Pooling=True;MultipleActiveResultSets=False;Encrypt=False;TrustServerCertificate=True;Application Name=HmsIntegrationTests;";

    public const string TestJwtSigningKey = "TEST_ONLY_ISOLATED_HMS_JWT_SIGNING_KEY_2026_AT_LEAST_64_BYTES_LONG";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // UseSetting injects configuration before WebApplication.CreateBuilder reads settings.
        builder.UseSetting("ConnectionStrings:DefaultConnection", TestConnectionString);
        builder.UseSetting("Jwt:Issuer", "HMS.API");
        builder.UseSetting("Jwt:Audience", "HMS.Clients");
        builder.UseSetting("Jwt:SigningKey", TestJwtSigningKey);
        builder.UseSetting("Jwt:AccessTokenMinutes", "15");
        builder.UseSetting("Jwt:RefreshTokenDays", "7");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "500");
        builder.UseSetting("Platform:SeedFoundationDefaultsOnStartup", "false");
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<IsolatedHmsWebApplicationFactory>>();

        var actualDbName = dbContext.Database.GetDbConnection().Database;
        if (!string.Equals(actualDbName, TestDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Safety abort: integration test factory targeted '{actualDbName}' instead of isolated '{TestDatabaseName}'.");
        }

        await dbContext.Database.MigrateAsync();
        await PlatformFoundationSeeder.SeedAsync(dbContext, logger);
        await MasterDataSeeder.SeedAsync(dbContext, logger);

        // Run RbacSeeder twice to verify idempotency.
        await RbacSeeder.SeedAsync(dbContext, logger);
        await RbacSeeder.SeedAsync(dbContext, logger);

        var provisioning = scope.ServiceProvider.GetRequiredService<ISuperAdminProvisioningService>();
        await provisioning.ProvisionInitialSuperAdminAsync(
            "superadmin_test",
            "superadmin.test@hms.local",
            "Test Super Administrator",
            "SuperAdmin@2026!");
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();

        try
        {
            const string masterConnStr = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;";
            await using var conn = new SqlConnection(masterConnStr);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
                IF DB_ID(N'{TestDatabaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{TestDatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{TestDatabaseName}];
                END";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best-effort cleanup for ephemeral test database
        }
    }
}
