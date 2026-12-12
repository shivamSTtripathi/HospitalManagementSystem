using HMS.Domain.Entities.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

// ==================== Laboratory Information System (LIS) ====================

public sealed class LabTestMasterConfiguration : IEntityTypeConfiguration<LabTestMaster>
{
    public void Configure(EntityTypeBuilder<LabTestMaster> builder)
    {
        builder.ToTable("LabTestMasters");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Code).IsRequired().HasMaxLength(40);
        builder.Property(t => t.Name).IsRequired().HasMaxLength(200);
        builder.Property(t => t.Category).IsRequired().HasMaxLength(80);
        builder.Property(t => t.SampleType).IsRequired().HasMaxLength(80);
        builder.Property(t => t.ContainerType).HasMaxLength(80);
        builder.Property(t => t.Methodology).HasMaxLength(150);
        builder.Property(t => t.Price).HasPrecision(18, 2);
        builder.Property(t => t.Unit).HasMaxLength(40);
        builder.Property(t => t.NormalRangeLow).HasPrecision(12, 3);
        builder.Property(t => t.NormalRangeHigh).HasPrecision(12, 3);
        builder.Property(t => t.CriticalLow).HasPrecision(12, 3);
        builder.Property(t => t.CriticalHigh).HasPrecision(12, 3);
        builder.Property(t => t.ReferenceRangeText).HasMaxLength(500);
        builder.Property(t => t.CreatedBy).HasMaxLength(128);
        builder.Property(t => t.UpdatedBy).HasMaxLength(128);
        builder.Property(t => t.DeletedBy).HasMaxLength(128);
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.HasIndex(t => new { t.HospitalId, t.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(t => new { t.HospitalId, t.Category, t.IsActive });

        builder.HasOne(t => t.Hospital).WithMany().HasForeignKey(t => t.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LabTestProfileConfiguration : IEntityTypeConfiguration<LabTestProfile>
{
    public void Configure(EntityTypeBuilder<LabTestProfile> builder)
    {
        builder.ToTable("LabTestProfiles");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.ProfileCode).IsRequired().HasMaxLength(40);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Category).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Price).HasPrecision(18, 2);
        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.ProfileCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LabTestProfileItemConfiguration : IEntityTypeConfiguration<LabTestProfileItem>
{
    public void Configure(EntityTypeBuilder<LabTestProfileItem> builder)
    {
        builder.ToTable("LabTestProfileItems");
        builder.HasKey(i => i.Id);

        builder.HasIndex(i => new { i.LabTestProfileId, i.LabTestMasterId }).IsUnique();

        builder.HasOne(i => i.LabTestProfile)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.LabTestProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.LabTestMaster)
            .WithMany()
            .HasForeignKey(i => i.LabTestMasterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LabOrderConfiguration : IEntityTypeConfiguration<LabOrder>
{
    public void Configure(EntityTypeBuilder<LabOrder> builder)
    {
        builder.ToTable("LabOrders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.OrderNumber).IsRequired().HasMaxLength(64);
        builder.Property(o => o.ClinicalNotes).HasMaxLength(1000);
        builder.Property(o => o.ApprovedBy).HasMaxLength(128);
        builder.Property(o => o.CancellationReason).HasMaxLength(500);
        builder.Property(o => o.CreatedBy).HasMaxLength(128);
        builder.Property(o => o.UpdatedBy).HasMaxLength(128);
        builder.Property(o => o.DeletedBy).HasMaxLength(128);
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.HasIndex(o => new { o.HospitalId, o.OrderNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(o => new { o.HospitalId, o.BranchId, o.Status, o.Priority });
        builder.HasIndex(o => new { o.HospitalId, o.PatientId, o.OrderedAtUtc });

        builder.HasOne(o => o.Hospital).WithMany().HasForeignKey(o => o.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Branch).WithMany().HasForeignKey(o => o.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Department).WithMany().HasForeignKey(o => o.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Patient).WithMany().HasForeignKey(o => o.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Doctor).WithMany().HasForeignKey(o => o.DoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LabOrderItemConfiguration : IEntityTypeConfiguration<LabOrderItem>
{
    public void Configure(EntityTypeBuilder<LabOrderItem> builder)
    {
        builder.ToTable("LabOrderItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.TestCode).IsRequired().HasMaxLength(40);
        builder.Property(i => i.TestName).IsRequired().HasMaxLength(200);
        builder.Property(i => i.SampleType).IsRequired().HasMaxLength(80);
        builder.Property(i => i.Barcode).HasMaxLength(64);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.Unit).HasMaxLength(40);
        builder.Property(i => i.NormalRangeLow).HasPrecision(12, 3);
        builder.Property(i => i.NormalRangeHigh).HasPrecision(12, 3);
        builder.Property(i => i.CriticalLow).HasPrecision(12, 3);
        builder.Property(i => i.CriticalHigh).HasPrecision(12, 3);
        builder.Property(i => i.ReferenceRangeText).HasMaxLength(500);
        builder.Property(i => i.SampleCollectedBy).HasMaxLength(128);
        builder.Property(i => i.RejectionReason).HasMaxLength(500);
        builder.Property(i => i.NumericResult).HasPrecision(12, 3);
        builder.Property(i => i.ResultValue).HasMaxLength(500);
        builder.Property(i => i.Remarks).HasMaxLength(1000);
        builder.Property(i => i.ProcessedBy).HasMaxLength(128);
        builder.Property(i => i.VerifiedBy).HasMaxLength(128);
        builder.Property(i => i.ApprovedBy).HasMaxLength(128);
        builder.Property(i => i.CreatedBy).HasMaxLength(128);
        builder.Property(i => i.UpdatedBy).HasMaxLength(128);
        builder.Property(i => i.DeletedBy).HasMaxLength(128);
        builder.Property(i => i.RowVersion).IsRowVersion();

        builder.HasIndex(i => new { i.HospitalId, i.Barcode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Barcode] IS NOT NULL");

        builder.HasIndex(i => new { i.LabOrderId, i.SampleStatus, i.ResultStatus });

        builder.HasOne(i => i.LabOrder)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.LabOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.LabTestMaster)
            .WithMany()
            .HasForeignKey(i => i.LabTestMasterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LabCriticalAlertConfiguration : IEntityTypeConfiguration<LabCriticalAlert>
{
    public void Configure(EntityTypeBuilder<LabCriticalAlert> builder)
    {
        builder.ToTable("LabCriticalAlerts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TestName).IsRequired().HasMaxLength(200);
        builder.Property(a => a.CriticalValue).IsRequired().HasMaxLength(200);
        builder.Property(a => a.ReferenceSummary).HasMaxLength(500);
        builder.Property(a => a.AcknowledgedBy).HasMaxLength(128);
        builder.Property(a => a.AcknowledgmentNotes).HasMaxLength(1000);
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);
        builder.Property(a => a.DeletedBy).HasMaxLength(128);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasIndex(a => new { a.HospitalId, a.IsAcknowledged, a.TriggeredAtUtc });

        builder.HasOne(a => a.LabOrder)
            .WithMany(o => o.CriticalAlerts)
            .HasForeignKey(a => a.LabOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.LabOrderItem)
            .WithMany()
            .HasForeignKey(a => a.LabOrderItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Patient)
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Radiology Information System (RIS) & PACS ====================

public sealed class RadiologyServiceMasterConfiguration : IEntityTypeConfiguration<RadiologyServiceMaster>
{
    public void Configure(EntityTypeBuilder<RadiologyServiceMaster> builder)
    {
        builder.ToTable("RadiologyServiceMasters");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Code).IsRequired().HasMaxLength(40);
        builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Modality).IsRequired().HasMaxLength(80);
        builder.Property(s => s.BodyPart).HasMaxLength(100);
        builder.Property(s => s.Price).HasPrecision(18, 2);
        builder.Property(s => s.PreparationInstructions).HasMaxLength(1000);
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.UpdatedBy).HasMaxLength(128);
        builder.Property(s => s.DeletedBy).HasMaxLength(128);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => new { s.HospitalId, s.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(s => new { s.HospitalId, s.Modality, s.IsActive });

        builder.HasOne(s => s.Hospital).WithMany().HasForeignKey(s => s.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RadiologyOrderConfiguration : IEntityTypeConfiguration<RadiologyOrder>
{
    public void Configure(EntityTypeBuilder<RadiologyOrder> builder)
    {
        builder.ToTable("RadiologyOrders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.OrderNumber).IsRequired().HasMaxLength(64);
        builder.Property(o => o.AccessionNumber).IsRequired().HasMaxLength(64);
        builder.Property(o => o.Modality).IsRequired().HasMaxLength(80);
        builder.Property(o => o.ProcedureName).IsRequired().HasMaxLength(200);
        builder.Property(o => o.Price).HasPrecision(18, 2);
        builder.Property(o => o.ClinicalIndication).HasMaxLength(1000);
        builder.Property(o => o.ScheduledBy).HasMaxLength(128);
        builder.Property(o => o.StudyInstanceUid).HasMaxLength(128);
        builder.Property(o => o.PacsStudyUrl).HasMaxLength(500);
        builder.Property(o => o.AcquiredBy).HasMaxLength(128);
        builder.Property(o => o.CancellationReason).HasMaxLength(500);
        builder.Property(o => o.CreatedBy).HasMaxLength(128);
        builder.Property(o => o.UpdatedBy).HasMaxLength(128);
        builder.Property(o => o.DeletedBy).HasMaxLength(128);
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.HasIndex(o => new { o.HospitalId, o.OrderNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(o => new { o.HospitalId, o.AccessionNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(o => new { o.HospitalId, o.BranchId, o.Status, o.Priority });
        builder.HasIndex(o => new { o.HospitalId, o.PatientId, o.OrderedAtUtc });

        builder.HasOne(o => o.Hospital).WithMany().HasForeignKey(o => o.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Branch).WithMany().HasForeignKey(o => o.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Department).WithMany().HasForeignKey(o => o.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Patient).WithMany().HasForeignKey(o => o.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Doctor).WithMany().HasForeignKey(o => o.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.RadiologyServiceMaster).WithMany().HasForeignKey(o => o.RadiologyServiceMasterId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RadiologyReportConfiguration : IEntityTypeConfiguration<RadiologyReport>
{
    public void Configure(EntityTypeBuilder<RadiologyReport> builder)
    {
        builder.ToTable("RadiologyReports");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ReportNumber).IsRequired().HasMaxLength(64);
        builder.Property(r => r.Technique).HasMaxLength(500);
        builder.Property(r => r.Findings).IsRequired().HasMaxLength(4000);
        builder.Property(r => r.Impression).IsRequired().HasMaxLength(2000);
        builder.Property(r => r.Recommendations).HasMaxLength(2000);
        builder.Property(r => r.DraftedBy).HasMaxLength(128);
        builder.Property(r => r.VerifiedBy).HasMaxLength(128);
        builder.Property(r => r.ApprovedBy).HasMaxLength(128);
        builder.Property(r => r.CreatedBy).HasMaxLength(128);
        builder.Property(r => r.UpdatedBy).HasMaxLength(128);
        builder.Property(r => r.DeletedBy).HasMaxLength(128);
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => r.RadiologyOrderId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(r => new { r.HospitalId, r.ReportNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(r => r.RadiologyOrder)
            .WithOne(o => o.Report)
            .HasForeignKey<RadiologyReport>(r => r.RadiologyOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
