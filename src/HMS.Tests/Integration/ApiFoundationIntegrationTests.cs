using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace HMS.Tests.Integration;

public sealed class ApiFoundationIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiFoundationIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
        });
    }

    [Fact]
    public async Task HealthEndpoint_ShouldReturnHealthyAndConnectedHmsDatabase()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-ID").Should().BeTrue();

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<PlatformStatusDto>>();
        payload.Should().NotBeNull();
        payload!.Success.Should().BeTrue();
        payload.Data.Should().NotBeNull();
        payload.Data!.Database.CanConnect.Should().BeTrue();
        payload.Data.Database.DatabaseName.Should().Be("HMS");
    }

    [Fact]
    public async Task SystemSettingsEndpoint_ShouldRequireAuthenticationInPhase2()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/system/settings");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SwaggerJson_ShouldBeAvailableInDevelopment()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("Enterprise Hospital Management System (HMS) API");
    }

    [Fact]
    public async Task DesignTimeDbContextFactory_ShouldConnectToHmsWithoutPendingMigrations()
    {
        var factory = new HmsDbContextFactory();
        await using var dbContext = factory.CreateDbContext([]);

        var canConnect = await dbContext.Database.CanConnectAsync();
        var pending = await dbContext.Database.GetPendingMigrationsAsync();

        canConnect.Should().BeTrue();
        pending.Should().BeEmpty();
    }
}
