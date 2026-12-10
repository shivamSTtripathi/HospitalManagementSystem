using HMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

public sealed class ErrorLogConfiguration : IEntityTypeConfiguration<ErrorLog>
{
    public void Configure(EntityTypeBuilder<ErrorLog> builder)
    {
        builder.ToTable("ErrorLogs");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();

        builder.Property(x => x.TraceId)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.RequestPath).HasMaxLength(512);
        builder.Property(x => x.HttpMethod).HasMaxLength(16);
        builder.Property(x => x.ExceptionType).IsRequired().HasMaxLength(256);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.UserId).HasMaxLength(128);
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => x.CreatedAtUtc);
        builder.HasIndex(x => x.TraceId);
    }
}
