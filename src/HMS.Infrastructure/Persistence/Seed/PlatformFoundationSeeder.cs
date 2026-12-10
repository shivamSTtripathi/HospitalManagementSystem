using HMS.Domain.Entities;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HMS.Infrastructure.Persistence.Seed;

/// <summary>
/// Non-destructive, idempotent seed for baseline platform configuration and feature flags.
/// Does not seed fake clinical, patient, or operational records.
/// </summary>
public static class PlatformFoundationSeeder
{
    public static async Task SeedAsync(HmsDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        var defaultSettings = new List<SystemSetting>
        {
            new("Platform.DefaultLocale", "en-IN", "Localization", SettingDataType.String, "Default system locale"),
            new("Platform.DefaultCurrency", "INR", "Localization", SettingDataType.String, "Default currency code"),
            new("Platform.DefaultTimezone", "Asia/Kolkata", "Localization", SettingDataType.String, "Default hospital timezone"),
            new("Platform.MaintenanceMode", "false", "Platform", SettingDataType.Boolean, "Enables global maintenance mode"),
            new("Security.AuditRetentionDays", "2555", "Security", SettingDataType.Integer, "Minimum audit trail retention period in days")
        };

        var existingKeys = await dbContext.SystemSettings
            .AsNoTracking()
            .Select(x => x.Key)
            .ToListAsync(cancellationToken);

        var missingSettings = defaultSettings
            .Where(s => !existingKeys.Contains(s.Key, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (missingSettings.Count > 0)
        {
            dbContext.SystemSettings.AddRange(missingSettings);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} missing baseline SystemSettings entries.", missingSettings.Count);
        }

        var defaultFlags = new List<FeatureFlag>
        {
            new("PATIENT_PORTAL", "Patient Portal", true, FeatureScope.Platform, "Controls patient self-service portal availability"),
            new("TELEMEDICINE", "Telemedicine", false, FeatureScope.Hospital, "Controls online telemedicine consultation integrations"),
            new("ABDM_ABHA_INTEGRATION", "ABDM / ABHA Integration", false, FeatureScope.Hospital, "Controls external ABHA health ID integration when configured"),
            new("PACS_DICOM_INTEGRATION", "PACS / DICOM Integration", false, FeatureScope.Hospital, "Controls external radiology PACS/DICOM integration")
        };

        var existingFlags = await dbContext.FeatureFlags
            .AsNoTracking()
            .Select(f => f.Code)
            .ToListAsync(cancellationToken);

        var missingFlags = defaultFlags
            .Where(f => !existingFlags.Contains(f.Code, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (missingFlags.Count > 0)
        {
            dbContext.FeatureFlags.AddRange(missingFlags);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} missing baseline FeatureFlags entries.", missingFlags.Count);
        }
    }
}
