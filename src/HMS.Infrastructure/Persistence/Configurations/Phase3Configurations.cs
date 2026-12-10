using HMS.Domain.Entities.MasterData;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

public sealed class MasterDataCategoryConfiguration : IEntityTypeConfiguration<MasterDataCategory>
{
    public void Configure(EntityTypeBuilder<MasterDataCategory> builder)
    {
        builder.ToTable("MasterDataCategories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Code).IsRequired().HasMaxLength(80);
        builder.HasIndex(c => c.Code).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Description).HasMaxLength(500);
        builder.Property(c => c.CreatedBy).HasMaxLength(128);
        builder.Property(c => c.UpdatedBy).HasMaxLength(128);
        builder.Property(c => c.DeletedBy).HasMaxLength(128);
        builder.Property(c => c.RowVersion).IsRowVersion();
    }
}

public sealed class MasterDataValueConfiguration : IEntityTypeConfiguration<MasterDataValue>
{
    public void Configure(EntityTypeBuilder<MasterDataValue> builder)
    {
        builder.ToTable("MasterDataValues");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Code).IsRequired().HasMaxLength(80);
        builder.Property(v => v.Name).IsRequired().HasMaxLength(150);
        builder.Property(v => v.Description).HasMaxLength(500);
        builder.Property(v => v.CreatedBy).HasMaxLength(128);
        builder.Property(v => v.UpdatedBy).HasMaxLength(128);
        builder.Property(v => v.DeletedBy).HasMaxLength(128);
        builder.Property(v => v.RowVersion).IsRowVersion();

        builder.HasIndex(v => new { v.CategoryId, v.HospitalId, v.Code });
        builder.HasOne(v => v.Category)
            .WithMany(c => c.Values)
            .HasForeignKey(v => v.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NumberSequenceConfiguration : IEntityTypeConfiguration<NumberSequence>
{
    public void Configure(EntityTypeBuilder<NumberSequence> builder)
    {
        builder.ToTable("NumberSequences");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.SequenceType).IsRequired().HasMaxLength(50);
        builder.Property(n => n.ScopeKey).IsRequired().HasMaxLength(80);
        builder.Property(n => n.Prefix).IsRequired().HasMaxLength(40);
        builder.Property(n => n.CreatedBy).HasMaxLength(128);
        builder.Property(n => n.UpdatedBy).HasMaxLength(128);
        builder.Property(n => n.DeletedBy).HasMaxLength(128);
        builder.Property(n => n.RowVersion).IsRowVersion();

        builder.HasIndex(n => new { n.HospitalId, n.SequenceType, n.ScopeKey })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}

public sealed class HospitalConfiguration : IEntityTypeConfiguration<Hospital>
{
    public void Configure(EntityTypeBuilder<Hospital> builder)
    {
        builder.ToTable("Hospitals");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Name).IsRequired().HasMaxLength(200);
        builder.Property(h => h.Code).IsRequired().HasMaxLength(30);
        builder.HasIndex(h => h.Code).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.Property(h => h.RegistrationNumber).HasMaxLength(100);
        builder.Property(h => h.LicenseNumber).HasMaxLength(100);
        builder.Property(h => h.HospitalType).IsRequired().HasMaxLength(80);
        builder.Property(h => h.AddressLine1).IsRequired().HasMaxLength(250);
        builder.Property(h => h.AddressLine2).HasMaxLength(250);
        builder.Property(h => h.City).IsRequired().HasMaxLength(100);
        builder.Property(h => h.State).IsRequired().HasMaxLength(100);
        builder.Property(h => h.PinCode).IsRequired().HasMaxLength(20);
        builder.Property(h => h.Country).IsRequired().HasMaxLength(100);
        builder.Property(h => h.ContactNumber).IsRequired().HasMaxLength(30);
        builder.Property(h => h.Email).IsRequired().HasMaxLength(256);
        builder.Property(h => h.Website).HasMaxLength(256);
        builder.Property(h => h.TimeZoneId).IsRequired().HasMaxLength(80);
        builder.Property(h => h.CurrencyCode).IsRequired().HasMaxLength(10);
        builder.Property(h => h.CreatedBy).HasMaxLength(128);
        builder.Property(h => h.UpdatedBy).HasMaxLength(128);
        builder.Property(h => h.DeletedBy).HasMaxLength(128);
        builder.Property(h => h.RowVersion).IsRowVersion();

        builder.HasIndex(h => h.IsActive);
        builder.HasIndex(h => h.City);
    }
}

public sealed class HospitalBranchConfiguration : IEntityTypeConfiguration<HospitalBranch>
{
    public void Configure(EntityTypeBuilder<HospitalBranch> builder)
    {
        builder.ToTable("HospitalBranches");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Name).IsRequired().HasMaxLength(200);
        builder.Property(b => b.Code).IsRequired().HasMaxLength(30);
        builder.HasIndex(b => new { b.HospitalId, b.Code }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.Property(b => b.AddressLine1).IsRequired().HasMaxLength(250);
        builder.Property(b => b.AddressLine2).HasMaxLength(250);
        builder.Property(b => b.City).IsRequired().HasMaxLength(100);
        builder.Property(b => b.State).IsRequired().HasMaxLength(100);
        builder.Property(b => b.PinCode).IsRequired().HasMaxLength(20);
        builder.Property(b => b.Country).IsRequired().HasMaxLength(100);
        builder.Property(b => b.ContactNumber).IsRequired().HasMaxLength(30);
        builder.Property(b => b.Email).IsRequired().HasMaxLength(256);
        builder.Property(b => b.CreatedBy).HasMaxLength(128);
        builder.Property(b => b.UpdatedBy).HasMaxLength(128);
        builder.Property(b => b.DeletedBy).HasMaxLength(128);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasOne(b => b.Hospital)
            .WithMany(h => h.Branches)
            .HasForeignKey(b => b.HospitalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Name).IsRequired().HasMaxLength(150);
        builder.Property(d => d.Code).IsRequired().HasMaxLength(30);
        builder.HasIndex(d => new { d.HospitalId, d.BranchId, d.Code }).HasFilter("[IsDeleted] = 0");

        builder.Property(d => d.Category).IsRequired().HasMaxLength(80);
        builder.Property(d => d.Description).HasMaxLength(500);
        builder.Property(d => d.DepartmentHeadName).HasMaxLength(150);
        builder.Property(d => d.ContactNumber).HasMaxLength(30);
        builder.Property(d => d.Email).HasMaxLength(256);
        builder.Property(d => d.CreatedBy).HasMaxLength(128);
        builder.Property(d => d.UpdatedBy).HasMaxLength(128);
        builder.Property(d => d.DeletedBy).HasMaxLength(128);
        builder.Property(d => d.RowVersion).IsRowVersion();

        builder.HasOne(d => d.Hospital)
            .WithMany(h => h.Departments)
            .HasForeignKey(d => d.HospitalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Branch)
            .WithMany(b => b.Departments)
            .HasForeignKey(d => d.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.DoctorCode).IsRequired().HasMaxLength(40);
        builder.HasIndex(d => new { d.HospitalId, d.DoctorCode }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.Property(d => d.MedicalRegistrationNumber).IsRequired().HasMaxLength(100);
        builder.HasIndex(d => new { d.HospitalId, d.MedicalRegistrationNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasIndex(d => new { d.HospitalId, d.UserId })
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL AND [IsDeleted] = 0");

        builder.Property(d => d.EmployeeCode).HasMaxLength(50);
        builder.Property(d => d.FullName).IsRequired().HasMaxLength(200);
        builder.Property(d => d.Gender).HasMaxLength(30);
        builder.Property(d => d.ContactNumber).IsRequired().HasMaxLength(30);
        builder.Property(d => d.Email).IsRequired().HasMaxLength(256);
        builder.Property(d => d.Qualification).IsRequired().HasMaxLength(250);
        builder.Property(d => d.Specialization).IsRequired().HasMaxLength(150);
        builder.Property(d => d.Bio).HasMaxLength(1000);
        builder.Property(d => d.ConsultationFee).HasPrecision(18, 2);
        builder.Property(d => d.CreatedBy).HasMaxLength(128);
        builder.Property(d => d.UpdatedBy).HasMaxLength(128);
        builder.Property(d => d.DeletedBy).HasMaxLength(128);
        builder.Property(d => d.RowVersion).IsRowVersion();

        builder.HasOne(d => d.Hospital).WithMany().HasForeignKey(d => d.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.PrimaryBranch).WithMany().HasForeignKey(d => d.PrimaryBranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DoctorDepartmentConfiguration : IEntityTypeConfiguration<DoctorDepartment>
{
    public void Configure(EntityTypeBuilder<DoctorDepartment> builder)
    {
        builder.ToTable("DoctorDepartments");
        builder.HasKey(dd => dd.Id);
        builder.HasIndex(dd => new { dd.DoctorId, dd.DepartmentId }).IsUnique();
        builder.Property(dd => dd.AssignedBy).HasMaxLength(128);

        builder.HasOne(dd => dd.Doctor).WithMany(d => d.DoctorDepartments).HasForeignKey(dd => dd.DoctorId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(dd => dd.Department).WithMany(d => d.DoctorDepartments).HasForeignKey(dd => dd.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(dd => dd.Branch).WithMany().HasForeignKey(dd => dd.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StaffMemberConfiguration : IEntityTypeConfiguration<StaffMember>
{
    public void Configure(EntityTypeBuilder<StaffMember> builder)
    {
        builder.ToTable("Staff");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.StaffCode).IsRequired().HasMaxLength(40);
        builder.HasIndex(s => new { s.HospitalId, s.StaffCode }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasIndex(s => new { s.HospitalId, s.UserId })
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL AND [IsDeleted] = 0");

        builder.Property(s => s.EmployeeCode).HasMaxLength(50);
        builder.Property(s => s.FullName).IsRequired().HasMaxLength(200);
        builder.Property(s => s.ContactNumber).IsRequired().HasMaxLength(30);
        builder.Property(s => s.Email).IsRequired().HasMaxLength(256);
        builder.Property(s => s.Designation).IsRequired().HasMaxLength(120);
        builder.Property(s => s.StaffCategory).IsRequired().HasMaxLength(80);
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.UpdatedBy).HasMaxLength(128);
        builder.Property(s => s.DeletedBy).HasMaxLength(128);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasOne(s => s.Hospital).WithMany().HasForeignKey(s => s.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Branch).WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Department).WithMany().HasForeignKey(s => s.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.RegistrationNumber).IsRequired().HasMaxLength(50);
        builder.HasIndex(p => new { p.HospitalId, p.RegistrationNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasIndex(p => new { p.HospitalId, p.FullName });
        builder.HasIndex(p => new { p.HospitalId, p.ContactNumber });

        builder.Property(p => p.FullName).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Gender).IsRequired().HasMaxLength(30);
        builder.Property(p => p.BloodGroup).HasMaxLength(20);
        builder.Property(p => p.ContactNumber).IsRequired().HasMaxLength(30);
        builder.Property(p => p.Email).HasMaxLength(256);
        builder.Property(p => p.PatientType).IsRequired().HasMaxLength(60);
        builder.Property(p => p.RegistrationSource).IsRequired().HasMaxLength(60);
        builder.Property(p => p.AdministrativeNotes).HasMaxLength(1000);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.RegisteredBranch).WithMany().HasForeignKey(p => p.RegisteredBranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PatientAddressConfiguration : IEntityTypeConfiguration<PatientAddress>
{
    public void Configure(EntityTypeBuilder<PatientAddress> builder)
    {
        builder.ToTable("PatientAddresses");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.AddressType).IsRequired().HasMaxLength(40);
        builder.Property(a => a.AddressLine1).IsRequired().HasMaxLength(250);
        builder.Property(a => a.AddressLine2).HasMaxLength(250);
        builder.Property(a => a.City).IsRequired().HasMaxLength(100);
        builder.Property(a => a.State).IsRequired().HasMaxLength(100);
        builder.Property(a => a.PinCode).IsRequired().HasMaxLength(20);
        builder.Property(a => a.Country).IsRequired().HasMaxLength(100);
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);
        builder.Property(a => a.DeletedBy).HasMaxLength(128);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasOne(a => a.Patient).WithMany(p => p.Addresses).HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PatientContactConfiguration : IEntityTypeConfiguration<PatientContact>
{
    public void Configure(EntityTypeBuilder<PatientContact> builder)
    {
        builder.ToTable("PatientContacts");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.ContactPersonName).IsRequired().HasMaxLength(200);
        builder.Property(c => c.Relationship).IsRequired().HasMaxLength(60);
        builder.Property(c => c.ContactNumber).IsRequired().HasMaxLength(30);
        builder.Property(c => c.AlternateNumber).HasMaxLength(30);
        builder.Property(c => c.CreatedBy).HasMaxLength(128);
        builder.Property(c => c.UpdatedBy).HasMaxLength(128);
        builder.Property(c => c.DeletedBy).HasMaxLength(128);
        builder.Property(c => c.RowVersion).IsRowVersion();

        builder.HasOne(c => c.Patient).WithMany(p => p.Contacts).HasForeignKey(c => c.PatientId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PatientDuplicateReviewConfiguration : IEntityTypeConfiguration<PatientDuplicateReview>
{
    public void Configure(EntityTypeBuilder<PatientDuplicateReview> builder)
    {
        builder.ToTable("PatientDuplicateReviews");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.MatchReason).IsRequired().HasMaxLength(300);
        builder.Property(r => r.ReviewNotes).HasMaxLength(1000);
        builder.Property(r => r.ReviewedBy).HasMaxLength(128);
        builder.Property(r => r.CreatedBy).HasMaxLength(128);
        builder.Property(r => r.UpdatedBy).HasMaxLength(128);
        builder.Property(r => r.DeletedBy).HasMaxLength(128);
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => new { r.HospitalId, r.Status });

        builder.HasOne(r => r.PrimaryPatient).WithMany().HasForeignKey(r => r.PrimaryPatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.CandidatePatient).WithMany().HasForeignKey(r => r.CandidatePatientId).OnDelete(DeleteBehavior.Restrict);
    }
}
