using HMS.Domain.Entities.Opd;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

public sealed class DoctorAvailabilityConfiguration : IEntityTypeConfiguration<DoctorAvailability>
{
    public void Configure(EntityTypeBuilder<DoctorAvailability> builder)
    {
        builder.ToTable("DoctorAvailabilities");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);
        builder.Property(a => a.DeletedBy).HasMaxLength(128);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasIndex(a => new { a.HospitalId, a.BranchId, a.DoctorId, a.DayOfWeek, a.IsActive });

        builder.HasOne(a => a.Hospital)
            .WithMany()
            .HasForeignKey(a => a.HospitalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Branch)
            .WithMany()
            .HasForeignKey(a => a.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Doctor)
            .WithMany()
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DoctorUnavailablePeriodConfiguration : IEntityTypeConfiguration<DoctorUnavailablePeriod>
{
    public void Configure(EntityTypeBuilder<DoctorUnavailablePeriod> builder)
    {
        builder.ToTable("DoctorUnavailablePeriods");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Reason).IsRequired().HasMaxLength(300);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.DoctorId, p.StartDateTimeUtc, p.EndDateTimeUtc });

        builder.HasOne(p => p.Hospital)
            .WithMany()
            .HasForeignKey(p => p.HospitalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Branch)
            .WithMany()
            .HasForeignKey(p => p.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Doctor)
            .WithMany()
            .HasForeignKey(p => p.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AppointmentNumber).IsRequired().HasMaxLength(64);
        builder.Property(a => a.AppointmentType).IsRequired().HasMaxLength(100);
        builder.Property(a => a.ConsultationType).IsRequired().HasMaxLength(100);
        builder.Property(a => a.BookingSource).IsRequired().HasMaxLength(64);
        builder.Property(a => a.ReasonForVisit).HasMaxLength(500);
        builder.Property(a => a.Notes).HasMaxLength(1000);
        builder.Property(a => a.CancellationReason).HasMaxLength(300);
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);
        builder.Property(a => a.DeletedBy).HasMaxLength(128);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasIndex(a => new { a.HospitalId, a.AppointmentNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // Enforce DB-level double-booking guard for active appointments at identical start time (Status: 6=Cancelled, 7=NoShow)
        builder.HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.StartTime })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Status] <> 6 AND [Status] <> 7");

        builder.HasIndex(a => new { a.HospitalId, a.BranchId, a.AppointmentDate, a.Status });
        builder.HasIndex(a => new { a.HospitalId, a.PatientId, a.AppointmentDate });

        builder.HasOne(a => a.Hospital).WithMany().HasForeignKey(a => a.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Branch).WithMany().HasForeignKey(a => a.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Department).WithMany().HasForeignKey(a => a.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Doctor).WithMany().HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Patient).WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.RescheduledFromAppointment)
            .WithMany()
            .HasForeignKey(a => a.RescheduledFromAppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AppointmentStatusHistoryConfiguration : IEntityTypeConfiguration<AppointmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<AppointmentStatusHistory> builder)
    {
        builder.ToTable("AppointmentStatusHistories");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.ChangedBy).HasMaxLength(128);
        builder.Property(h => h.Remarks).HasMaxLength(500);

        builder.HasIndex(h => new { h.AppointmentId, h.ChangedAtUtc });
        builder.HasOne(h => h.Appointment)
            .WithMany(a => a.StatusHistories)
            .HasForeignKey(h => h.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class OpdRegistrationConfiguration : IEntityTypeConfiguration<OpdRegistration>
{
    public void Configure(EntityTypeBuilder<OpdRegistration> builder)
    {
        builder.ToTable("OpdRegistrations");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.OpdNumber).IsRequired().HasMaxLength(64);
        builder.Property(o => o.ChiefComplaint).HasMaxLength(500);
        builder.Property(o => o.Notes).HasMaxLength(1000);
        builder.Property(o => o.CreatedBy).HasMaxLength(128);
        builder.Property(o => o.UpdatedBy).HasMaxLength(128);
        builder.Property(o => o.DeletedBy).HasMaxLength(128);
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.HasIndex(o => new { o.HospitalId, o.OpdNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(o => o.AppointmentId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [AppointmentId] IS NOT NULL AND [Status] <> 5");

        // Enforce DB-level guard against duplicate active OPD registration for same patient + doctor + date (Status: 4=Completed, 5=Cancelled)
        builder.HasIndex(o => new { o.HospitalId, o.PatientId, o.DoctorId, o.VisitDate })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Status] <> 4 AND [Status] <> 5");

        builder.HasIndex(o => new { o.HospitalId, o.BranchId, o.VisitDate, o.Status });

        builder.HasOne(o => o.Hospital).WithMany().HasForeignKey(o => o.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Branch).WithMany().HasForeignKey(o => o.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Department).WithMany().HasForeignKey(o => o.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Doctor).WithMany().HasForeignKey(o => o.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Patient).WithMany().HasForeignKey(o => o.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Appointment).WithMany().HasForeignKey(o => o.AppointmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class OpdQueueConfiguration : IEntityTypeConfiguration<OpdQueue>
{
    public void Configure(EntityTypeBuilder<OpdQueue> builder)
    {
        builder.ToTable("OpdQueues");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.CurrentRemarks).HasMaxLength(500);
        builder.Property(q => q.CreatedBy).HasMaxLength(128);
        builder.Property(q => q.UpdatedBy).HasMaxLength(128);
        builder.Property(q => q.DeletedBy).HasMaxLength(128);
        builder.Property(q => q.RowVersion).IsRowVersion();

        builder.HasIndex(q => q.OpdRegistrationId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(q => new { q.HospitalId, q.BranchId, q.DoctorId, q.QueueDate, q.TokenNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(q => new { q.HospitalId, q.QueueDate, q.Status });

        builder.HasOne(q => q.Hospital).WithMany().HasForeignKey(q => q.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(q => q.Branch).WithMany().HasForeignKey(q => q.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(q => q.Department).WithMany().HasForeignKey(q => q.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(q => q.Doctor).WithMany().HasForeignKey(q => q.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(q => q.Patient).WithMany().HasForeignKey(q => q.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(q => q.OpdRegistration)
            .WithOne(o => o.QueueEntry)
            .HasForeignKey<OpdQueue>(q => q.OpdRegistrationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class OpdQueueHistoryConfiguration : IEntityTypeConfiguration<OpdQueueHistory>
{
    public void Configure(EntityTypeBuilder<OpdQueueHistory> builder)
    {
        builder.ToTable("OpdQueueHistories");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.ChangedBy).HasMaxLength(128);
        builder.Property(h => h.Remarks).HasMaxLength(500);

        builder.HasIndex(h => new { h.OpdQueueId, h.ChangedAtUtc });
        builder.HasOne(h => h.OpdQueue)
            .WithMany(q => q.Histories)
            .HasForeignKey(h => h.OpdQueueId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ConsultationConfiguration : IEntityTypeConfiguration<Consultation>
{
    public void Configure(EntityTypeBuilder<Consultation> builder)
    {
        builder.ToTable("Consultations");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.ConsultationNumber).IsRequired().HasMaxLength(64);
        builder.Property(c => c.ChiefComplaint).IsRequired().HasMaxLength(1000);
        builder.Property(c => c.Symptoms).HasMaxLength(2000);
        builder.Property(c => c.ClinicalObservations).HasMaxLength(4000);
        builder.Property(c => c.ExaminationNotes).HasMaxLength(4000);
        builder.Property(c => c.PreliminaryDiagnosis).HasMaxLength(1000);
        builder.Property(c => c.DoctorNotes).HasMaxLength(4000);
        builder.Property(c => c.CompletedBy).HasMaxLength(128);
        builder.Property(c => c.CreatedBy).HasMaxLength(128);
        builder.Property(c => c.UpdatedBy).HasMaxLength(128);
        builder.Property(c => c.DeletedBy).HasMaxLength(128);
        builder.Property(c => c.RowVersion).IsRowVersion();

        builder.HasIndex(c => new { c.HospitalId, c.ConsultationNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(c => c.OpdRegistrationId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(c => new { c.HospitalId, c.PatientId, c.ConsultationDateUtc });
        builder.HasIndex(c => new { c.HospitalId, c.DoctorId, c.ConsultationDateUtc });

        builder.HasOne(c => c.Hospital).WithMany().HasForeignKey(c => c.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Branch).WithMany().HasForeignKey(c => c.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Department).WithMany().HasForeignKey(c => c.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Doctor).WithMany().HasForeignKey(c => c.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Patient).WithMany().HasForeignKey(c => c.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.OpdRegistration)
            .WithOne(o => o.Consultation)
            .HasForeignKey<Consultation>(c => c.OpdRegistrationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Appointment).WithMany().HasForeignKey(c => c.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.OpdQueue).WithMany().HasForeignKey(c => c.OpdQueueId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ConsultationVitalsConfiguration : IEntityTypeConfiguration<ConsultationVitals>
{
    public void Configure(EntityTypeBuilder<ConsultationVitals> builder)
    {
        builder.ToTable("ConsultationVitals");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.TemperatureCelsius).HasPrecision(5, 2);
        builder.Property(v => v.SpO2Percent).HasPrecision(5, 2);
        builder.Property(v => v.WeightKg).HasPrecision(6, 2);
        builder.Property(v => v.HeightCm).HasPrecision(6, 2);
        builder.Property(v => v.RecordedBy).HasMaxLength(128);
        builder.Property(v => v.CreatedBy).HasMaxLength(128);
        builder.Property(v => v.UpdatedBy).HasMaxLength(128);
        builder.Property(v => v.DeletedBy).HasMaxLength(128);
        builder.Property(v => v.RowVersion).IsRowVersion();

        builder.HasIndex(v => v.ConsultationId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(v => v.Consultation)
            .WithOne(c => c.Vitals)
            .HasForeignKey<ConsultationVitals>(v => v.ConsultationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
