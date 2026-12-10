using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace HMS.Infrastructure.Persistence;

/// <summary>
/// Design-time factory enabling EF Core CLI migrations without hardcoding connection strings.
/// </summary>
public sealed class HmsDbContextFactory : IDesignTimeDbContextFactory<HmsDbContext>
{
    public HmsDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var basePath = ResolveConfigurationBasePath();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string 'DefaultConnection' was not found in '{basePath}'. " +
                "Configure it in appsettings.Development.json or environment variables.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<HmsDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(HmsDbContext).Assembly.FullName);
        });

        return new HmsDbContext(optionsBuilder.Options);
    }

    private static string ResolveConfigurationBasePath()
    {
        var current = Directory.GetCurrentDirectory();
        var candidates = new[]
        {
            current,
            Path.Combine(current, "src", "HMS.API"),
            Path.GetFullPath(Path.Combine(current, "..", "HMS.API")),
            Path.GetFullPath(Path.Combine(current, "..", "..", "src", "HMS.API"))
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "appsettings.Development.json")) ||
                File.Exists(Path.Combine(candidate, "appsettings.json")))
            {
                return candidate;
            }
        }

        return current;
    }
}
