using HMS.Domain.Entities.Clinical;
using HMS.Domain.Entities.Inpatient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

// ==================== Clinical EMR, Allergies & Prescriptions ====================

public sealed class PatientAllergyConfiguration : IEntityTypeConfiguration<PatientAllergy>
{
    public void Configure(EntityTypeBuilder<PatientAllergy> builder)
    {
        builder.ToTable("PatientAllergies");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Allergen).IsRequired().HasMaxLength(200);
        builder.Property(a => a.AllergyType).IsRequired().HasMaxLength(80);
        builder.Property(a => a.Reaction).HasMaxLength(500);
        builder.Property(a => a.RecordedBy).HasMaxLength(128);
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);
        builder.Property(a => a.DeletedBy).HasMaxLength(128);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasIndex(a => new { a.HospitalId, a.PatientId, a.IsActive });

        builder.HasOne(a => a.Hospital).WithMany().HasForeignKey(a => a.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Patient).WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ClinicalRecordConfiguration : IEntityTypeConfiguration<ClinicalRecord>
{
    public void Configure(EntityTypeBuilder<ClinicalRecord> builder)
    {
        builder.ToTable("ClinicalRecords");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.RecordNumber).IsRequired().HasMaxLength(64);
        builder.Property(r => r.RecordType).IsRequired().HasMaxLength(80);
        builder.Property(r => r.Title).IsRequired().HasMaxLength(250);
        builder.Property(r => r.PresentComplaints).HasMaxLength(4000);
        builder.Property(r => r.MedicalHistory).HasMaxLength(4000);
        builder.Property(r => r.SurgicalHistory).HasMaxLength(4000);
        builder.Property(r => r.FamilyHistory).HasMaxLength(4000);
        builder.Property(r => r.ExaminationFindings).HasMaxLength(4000);
        builder.Property(r => r.Diagnosis).HasMaxLength(2000);
        builder.Property(r => r.TreatmentPlan).HasMaxLength(4000);
        builder.Property(r => r.SignedBy).HasMaxLength(128);
        builder.Property(r => r.CreatedBy).HasMaxLength(128);
        builder.Property(r => r.UpdatedBy).HasMaxLength(128);
        builder.Property(r => r.DeletedBy).HasMaxLength(128);
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => new { r.HospitalId, r.RecordNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(r => new { r.HospitalId, r.PatientId, r.Status });
        builder.HasIndex(r => new { r.HospitalId, r.DoctorId, r.CreatedAtUtc });
        builder.HasIndex(r => new { r.HospitalId, r.AdmissionId });

        builder.HasOne(r => r.Hospital).WithMany().HasForeignKey(r => r.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Branch).WithMany().HasForeignKey(r => r.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Department).WithMany().HasForeignKey(r => r.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Patient).WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Doctor).WithMany().HasForeignKey(r => r.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Consultation).WithMany().HasForeignKey(r => r.ConsultationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ClinicalRecordVersionConfiguration : IEntityTypeConfiguration<ClinicalRecordVersion>
{
    public void Configure(EntityTypeBuilder<ClinicalRecordVersion> builder)
    {
        builder.ToTable("ClinicalRecordVersions");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Title).IsRequired().HasMaxLength(250);
        builder.Property(v => v.PresentComplaints).HasMaxLength(4000);
        builder.Property(v => v.MedicalHistory).HasMaxLength(4000);
        builder.Property(v => v.SurgicalHistory).HasMaxLength(4000);
        builder.Property(v => v.FamilyHistory).HasMaxLength(4000);
        builder.Property(v => v.ExaminationFindings).HasMaxLength(4000);
        builder.Property(v => v.Diagnosis).HasMaxLength(2000);
        builder.Property(v => v.TreatmentPlan).HasMaxLength(4000);
        builder.Property(v => v.ChangeType).IsRequired().HasMaxLength(64);
        builder.Property(v => v.AmendmentReason).HasMaxLength(1000);
        builder.Property(v => v.AuthoredBy).IsRequired().HasMaxLength(128);

        builder.HasIndex(v => new { v.ClinicalRecordId, v.VersionNumber }).IsUnique();

        builder.HasOne(v => v.ClinicalRecord)
            .WithMany(r => r.Versions)
            .HasForeignKey(v => v.ClinicalRecordId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PrescriptionNumber).IsRequired().HasMaxLength(64);
        builder.Property(p => p.WarningSummary).HasMaxLength(1000);
        builder.Property(p => p.Notes).HasMaxLength(2000);
        builder.Property(p => p.ApprovedBy).HasMaxLength(128);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.PrescriptionNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(p => new { p.HospitalId, p.PatientId, p.PrescribedAtUtc });
        builder.HasIndex(p => new { p.HospitalId, p.DoctorId, p.Status });

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Branch).WithMany().HasForeignKey(p => p.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Department).WithMany().HasForeignKey(p => p.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Patient).WithMany().HasForeignKey(p => p.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Doctor).WithMany().HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Consultation).WithMany().HasForeignKey(p => p.ConsultationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PrescriptionItemConfiguration : IEntityTypeConfiguration<PrescriptionItem>
{
    public void Configure(EntityTypeBuilder<PrescriptionItem> builder)
    {
        builder.ToTable("PrescriptionItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.MedicineName).IsRequired().HasMaxLength(200);
        builder.Property(i => i.GenericName).HasMaxLength(200);
        builder.Property(i => i.Strength).HasMaxLength(80);
        builder.Property(i => i.DosageForm).IsRequired().HasMaxLength(80);
        builder.Property(i => i.Dosage).IsRequired().HasMaxLength(120);
        builder.Property(i => i.Route).IsRequired().HasMaxLength(80);
        builder.Property(i => i.Frequency).IsRequired().HasMaxLength(120);
        builder.Property(i => i.Instructions).HasMaxLength(500);

        builder.HasIndex(i => i.PrescriptionId);

        builder.HasOne(i => i.Prescription)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PrescriptionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Wards, Rooms & Beds ====================

public sealed class WardConfiguration : IEntityTypeConfiguration<Ward>
{
    public void Configure(EntityTypeBuilder<Ward> builder)
    {
        builder.ToTable("Wards");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Name).IsRequired().HasMaxLength(150);
        builder.Property(w => w.Code).IsRequired().HasMaxLength(40);
        builder.Property(w => w.WardCategory).IsRequired().HasMaxLength(80);
        builder.Property(w => w.Floor).HasMaxLength(50);
        builder.Property(w => w.Description).HasMaxLength(500);
        builder.Property(w => w.CreatedBy).HasMaxLength(128);
        builder.Property(w => w.UpdatedBy).HasMaxLength(128);
        builder.Property(w => w.DeletedBy).HasMaxLength(128);
        builder.Property(w => w.RowVersion).IsRowVersion();

        builder.HasIndex(w => new { w.HospitalId, w.BranchId, w.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(w => w.Hospital).WithMany().HasForeignKey(w => w.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(w => w.Branch).WithMany().HasForeignKey(w => w.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(w => w.Department).WithMany().HasForeignKey(w => w.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.RoomNumber).IsRequired().HasMaxLength(40);
        builder.Property(r => r.RoomType).IsRequired().HasMaxLength(80);
        builder.Property(r => r.DailyCharge).HasPrecision(18, 2);
        builder.Property(r => r.CreatedBy).HasMaxLength(128);
        builder.Property(r => r.UpdatedBy).HasMaxLength(128);
        builder.Property(r => r.DeletedBy).HasMaxLength(128);
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => new { r.WardId, r.RoomNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(r => r.Hospital).WithMany().HasForeignKey(r => r.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Branch).WithMany().HasForeignKey(r => r.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Ward).WithMany(w => w.Rooms).HasForeignKey(r => r.WardId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BedConfiguration : IEntityTypeConfiguration<Bed>
{
    public void Configure(EntityTypeBuilder<Bed> builder)
    {
        builder.ToTable("Beds");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.BedNumber).IsRequired().HasMaxLength(40);
        builder.Property(b => b.BedCategory).IsRequired().HasMaxLength(80);
        builder.Property(b => b.DailyRate).HasPrecision(18, 2);
        builder.Property(b => b.CreatedBy).HasMaxLength(128);
        builder.Property(b => b.UpdatedBy).HasMaxLength(128);
        builder.Property(b => b.DeletedBy).HasMaxLength(128);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => new { b.WardId, b.BedNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(b => new { b.HospitalId, b.BranchId, b.Status });

        builder.HasOne(b => b.Hospital).WithMany().HasForeignKey(b => b.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Branch).WithMany().HasForeignKey(b => b.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Ward).WithMany(w => w.Beds).HasForeignKey(b => b.WardId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Room).WithMany(r => r.Beds).HasForeignKey(b => b.RoomId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Inpatient (IPD) Admissions, Nursing & Discharge ====================

public sealed class AdmissionConfiguration : IEntityTypeConfiguration<Admission>
{
    public void Configure(EntityTypeBuilder<Admission> builder)
    {
        builder.ToTable("Admissions");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AdmissionNumber).IsRequired().HasMaxLength(64);
        builder.Property(a => a.AdmittingDiagnosis).IsRequired().HasMaxLength(1000);
        builder.Property(a => a.AdmissionNotes).HasMaxLength(2000);
        builder.Property(a => a.ApprovedBy).HasMaxLength(128);
        builder.Property(a => a.DischargedBy).HasMaxLength(128);
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);
        builder.Property(a => a.DeletedBy).HasMaxLength(128);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasIndex(a => new { a.HospitalId, a.AdmissionNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // Enforces at most one active IPD admission per patient per hospital (Discharged = 7, Cancelled = 8)
        builder.HasIndex(a => new { a.HospitalId, a.PatientId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Status] <> 7 AND [Status] <> 8");

        builder.HasIndex(a => new { a.HospitalId, a.BranchId, a.Status });
        builder.HasIndex(a => new { a.HospitalId, a.DoctorId, a.Status });

        builder.HasOne(a => a.Hospital).WithMany().HasForeignKey(a => a.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Branch).WithMany().HasForeignKey(a => a.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Department).WithMany().HasForeignKey(a => a.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Doctor).WithMany().HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Patient).WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.CurrentWard).WithMany().HasForeignKey(a => a.CurrentWardId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.CurrentBed).WithMany().HasForeignKey(a => a.CurrentBedId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BedAssignmentConfiguration : IEntityTypeConfiguration<BedAssignment>
{
    public void Configure(EntityTypeBuilder<BedAssignment> builder)
    {
        builder.ToTable("BedAssignments");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TransferReason).HasMaxLength(500);
        builder.Property(b => b.AssignedBy).HasMaxLength(128);
        builder.Property(b => b.CreatedBy).HasMaxLength(128);
        builder.Property(b => b.UpdatedBy).HasMaxLength(128);
        builder.Property(b => b.DeletedBy).HasMaxLength(128);
        builder.Property(b => b.RowVersion).IsRowVersion();

        // Prevents double bed allocation even under concurrent requests
        builder.HasIndex(b => b.BedId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [IsCurrent] = 1");

        builder.HasIndex(b => new { b.AdmissionId, b.IsCurrent });

        builder.HasOne(b => b.Admission)
            .WithMany(a => a.BedAssignments)
            .HasForeignKey(b => b.AdmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Ward).WithMany().HasForeignKey(b => b.WardId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Bed).WithMany().HasForeignKey(b => b.BedId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class IpdProgressNoteConfiguration : IEntityTypeConfiguration<IpdProgressNote>
{
    public void Configure(EntityTypeBuilder<IpdProgressNote> builder)
    {
        builder.ToTable("IpdProgressNotes");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.NoteType).IsRequired().HasMaxLength(80);
        builder.Property(n => n.ClinicalSummary).IsRequired().HasMaxLength(4000);
        builder.Property(n => n.Assessment).HasMaxLength(2000);
        builder.Property(n => n.Plan).HasMaxLength(2000);
        builder.Property(n => n.RecordedBy).HasMaxLength(128);
        builder.Property(n => n.CreatedBy).HasMaxLength(128);
        builder.Property(n => n.UpdatedBy).HasMaxLength(128);
        builder.Property(n => n.DeletedBy).HasMaxLength(128);
        builder.Property(n => n.RowVersion).IsRowVersion();

        builder.HasIndex(n => new { n.AdmissionId, n.NoteDateUtc });

        builder.HasOne(n => n.Admission)
            .WithMany(a => a.ProgressNotes)
            .HasForeignKey(n => n.AdmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Doctor).WithMany().HasForeignKey(n => n.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Patient).WithMany().HasForeignKey(n => n.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DischargeSummaryConfiguration : IEntityTypeConfiguration<DischargeSummary>
{
    public void Configure(EntityTypeBuilder<DischargeSummary> builder)
    {
        builder.ToTable("DischargeSummaries");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.SummaryNumber).IsRequired().HasMaxLength(64);
        builder.Property(d => d.DoctorClearedBy).HasMaxLength(128);
        builder.Property(d => d.NursingClearedBy).HasMaxLength(128);
        builder.Property(d => d.PharmacyClearedBy).HasMaxLength(128);
        builder.Property(d => d.BillingClearedBy).HasMaxLength(128);
        builder.Property(d => d.FinalDiagnosis).IsRequired().HasMaxLength(2000);
        builder.Property(d => d.TreatmentGiven).HasMaxLength(4000);
        builder.Property(d => d.ConditionAtDischarge).HasMaxLength(500);
        builder.Property(d => d.DischargeMedicationsSummary).HasMaxLength(4000);
        builder.Property(d => d.FollowUpInstructions).HasMaxLength(2000);
        builder.Property(d => d.FinalizedBy).HasMaxLength(128);
        builder.Property(d => d.CreatedBy).HasMaxLength(128);
        builder.Property(d => d.UpdatedBy).HasMaxLength(128);
        builder.Property(d => d.DeletedBy).HasMaxLength(128);
        builder.Property(d => d.RowVersion).IsRowVersion();

        builder.HasIndex(d => d.AdmissionId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(d => new { d.HospitalId, d.SummaryNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(d => d.Admission)
            .WithOne(a => a.DischargeSummary)
            .HasForeignKey<DischargeSummary>(d => d.AdmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Patient).WithMany().HasForeignKey(d => d.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Doctor).WithMany().HasForeignKey(d => d.DoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NursingAssignmentConfiguration : IEntityTypeConfiguration<NursingAssignment>
{
    public void Configure(EntityTypeBuilder<NursingAssignment> builder)
    {
        builder.ToTable("NursingAssignments");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.NurseName).IsRequired().HasMaxLength(200);
        builder.Property(n => n.ShiftName).IsRequired().HasMaxLength(60);
        builder.Property(n => n.HandoverNotes).HasMaxLength(1000);
        builder.Property(n => n.CreatedBy).HasMaxLength(128);
        builder.Property(n => n.UpdatedBy).HasMaxLength(128);
        builder.Property(n => n.DeletedBy).HasMaxLength(128);
        builder.Property(n => n.RowVersion).IsRowVersion();

        builder.HasIndex(n => new { n.AdmissionId, n.IsActive });

        builder.HasOne(n => n.Admission).WithMany().HasForeignKey(n => n.AdmissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NursingVitalRecordConfiguration : IEntityTypeConfiguration<NursingVitalRecord>
{
    public void Configure(EntityTypeBuilder<NursingVitalRecord> builder)
    {
        builder.ToTable("NursingVitalRecords");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.TemperatureCelsius).HasPrecision(5, 2);
        builder.Property(v => v.SpO2Percent).HasPrecision(5, 2);
        builder.Property(v => v.FallRiskLevel).HasMaxLength(50);
        builder.Property(v => v.RecordedBy).HasMaxLength(128);
        builder.Property(v => v.CreatedBy).HasMaxLength(128);
        builder.Property(v => v.UpdatedBy).HasMaxLength(128);
        builder.Property(v => v.DeletedBy).HasMaxLength(128);
        builder.Property(v => v.RowVersion).IsRowVersion();

        builder.HasIndex(v => new { v.AdmissionId, v.RecordedAtUtc });

        builder.HasOne(v => v.Admission).WithMany().HasForeignKey(v => v.AdmissionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(v => v.Patient).WithMany().HasForeignKey(v => v.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NursingNoteConfiguration : IEntityTypeConfiguration<NursingNote>
{
    public void Configure(EntityTypeBuilder<NursingNote> builder)
    {
        builder.ToTable("NursingNotes");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.NoteCategory).IsRequired().HasMaxLength(80);
        builder.Property(n => n.Notes).IsRequired().HasMaxLength(4000);
        builder.Property(n => n.RecordedBy).HasMaxLength(128);
        builder.Property(n => n.CreatedBy).HasMaxLength(128);
        builder.Property(n => n.UpdatedBy).HasMaxLength(128);
        builder.Property(n => n.DeletedBy).HasMaxLength(128);
        builder.Property(n => n.RowVersion).IsRowVersion();

        builder.HasIndex(n => new { n.AdmissionId, n.RecordedAtUtc });

        builder.HasOne(n => n.Admission).WithMany().HasForeignKey(n => n.AdmissionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Patient).WithMany().HasForeignKey(n => n.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MedicationAdministrationRecordConfiguration : IEntityTypeConfiguration<MedicationAdministrationRecord>
{
    public void Configure(EntityTypeBuilder<MedicationAdministrationRecord> builder)
    {
        builder.ToTable("MedicationAdministrationRecords");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.MedicationName).IsRequired().HasMaxLength(200);
        builder.Property(m => m.Dosage).IsRequired().HasMaxLength(120);
        builder.Property(m => m.Route).IsRequired().HasMaxLength(80);
        builder.Property(m => m.AdministeredBy).HasMaxLength(128);
        builder.Property(m => m.Notes).HasMaxLength(1000);
        builder.Property(m => m.CreatedBy).HasMaxLength(128);
        builder.Property(m => m.UpdatedBy).HasMaxLength(128);
        builder.Property(m => m.DeletedBy).HasMaxLength(128);
        builder.Property(m => m.RowVersion).IsRowVersion();

        builder.HasIndex(m => new { m.AdmissionId, m.ScheduledTimeUtc, m.Status });

        builder.HasOne(m => m.Admission).WithMany().HasForeignKey(m => m.AdmissionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Patient).WithMany().HasForeignKey(m => m.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Emergency Department & Triage ====================

public sealed class EmergencyCaseConfiguration : IEntityTypeConfiguration<EmergencyCase>
{
    public void Configure(EntityTypeBuilder<EmergencyCase> builder)
    {
        builder.ToTable("EmergencyCases");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.PatientName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ContactNumber).HasMaxLength(32);
        builder.Property(e => e.EmergencyNumber).IsRequired().HasMaxLength(64);
        builder.Property(e => e.ArrivalMode).IsRequired().HasMaxLength(80);
        builder.Property(e => e.ChiefComplaint).IsRequired().HasMaxLength(1000);
        builder.Property(e => e.InitialAssessmentNotes).HasMaxLength(2000);
        builder.Property(e => e.TreatmentNotes).HasMaxLength(4000);
        builder.Property(e => e.OutcomeNotes).HasMaxLength(2000);
        builder.Property(e => e.CreatedBy).HasMaxLength(128);
        builder.Property(e => e.UpdatedBy).HasMaxLength(128);
        builder.Property(e => e.DeletedBy).HasMaxLength(128);
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.HasIndex(e => new { e.HospitalId, e.EmergencyNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(e => new { e.HospitalId, e.BranchId, e.TriageCategory, e.Status });

        builder.HasOne(e => e.Hospital).WithMany().HasForeignKey(e => e.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Patient).WithMany().HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.AssignedDoctor).WithMany().HasForeignKey(e => e.AssignedDoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TriageAssessmentConfiguration : IEntityTypeConfiguration<TriageAssessment>
{
    public void Configure(EntityTypeBuilder<TriageAssessment> builder)
    {
        builder.ToTable("TriageAssessments");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TemperatureCelsius).HasPrecision(5, 2);
        builder.Property(t => t.SpO2Percent).HasPrecision(5, 2);
        builder.Property(t => t.ConsciousnessLevel).IsRequired().HasMaxLength(80);
        builder.Property(t => t.AllergiesFlagged).HasMaxLength(500);
        builder.Property(t => t.AssessmentNotes).HasMaxLength(2000);
        builder.Property(t => t.AssessedBy).HasMaxLength(128);
        builder.Property(t => t.CreatedBy).HasMaxLength(128);
        builder.Property(t => t.UpdatedBy).HasMaxLength(128);
        builder.Property(t => t.DeletedBy).HasMaxLength(128);
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.HasIndex(t => new { t.EmergencyCaseId, t.AssessedAtUtc });

        builder.HasOne(t => t.EmergencyCase)
            .WithMany(e => e.TriageAssessments)
            .HasForeignKey(t => t.EmergencyCaseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
