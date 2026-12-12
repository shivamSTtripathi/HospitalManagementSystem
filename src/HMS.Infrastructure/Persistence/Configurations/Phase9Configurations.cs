using HMS.Domain.Entities.BloodBank;
using HMS.Domain.Entities.Hr;
using HMS.Domain.Entities.Operations;
using HMS.Domain.Entities.OperationTheatre;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

// ==================== Operation Theatre Configurations ====================

public sealed class OperatingTheatreConfiguration : IEntityTypeConfiguration<OperatingTheatre>
{
    public void Configure(EntityTypeBuilder<OperatingTheatre> builder)
    {
        builder.ToTable("OperatingTheatres");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Code).IsRequired().HasMaxLength(40);
        builder.Property(o => o.Name).IsRequired().HasMaxLength(150);
        builder.Property(o => o.TheatreType).IsRequired().HasMaxLength(80);
        builder.Property(o => o.CreatedBy).HasMaxLength(128);
        builder.Property(o => o.UpdatedBy).HasMaxLength(128);
        builder.Property(o => o.DeletedBy).HasMaxLength(128);
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.HasIndex(o => new { o.BranchId, o.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(o => o.Hospital).WithMany().HasForeignKey(o => o.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Branch).WithMany().HasForeignKey(o => o.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SurgeryScheduleConfiguration : IEntityTypeConfiguration<SurgerySchedule>
{
    public void Configure(EntityTypeBuilder<SurgerySchedule> builder)
    {
        builder.ToTable("SurgerySchedules");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.SurgeryNumber).IsRequired().HasMaxLength(64);
        builder.Property(s => s.ProcedureName).IsRequired().HasMaxLength(250);
        builder.Property(s => s.Priority).IsRequired().HasMaxLength(40);
        builder.Property(s => s.AnesthesiaType).HasMaxLength(100);
        builder.Property(s => s.AnesthesiaNotes).HasMaxLength(1000);
        builder.Property(s => s.OperativeFindings).HasMaxLength(2000);
        builder.Property(s => s.PostOpInstructions).HasMaxLength(1500);
        builder.Property(s => s.Notes).HasMaxLength(1000);
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.UpdatedBy).HasMaxLength(128);
        builder.Property(s => s.DeletedBy).HasMaxLength(128);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => new { s.HospitalId, s.SurgeryNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(s => new { s.OperatingTheatreId, s.ScheduledStartUtc, s.ScheduledEndUtc });

        builder.HasOne(s => s.Hospital).WithMany().HasForeignKey(s => s.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Branch).WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.OperatingTheatre).WithMany().HasForeignKey(s => s.OperatingTheatreId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Patient).WithMany().HasForeignKey(s => s.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Admission).WithMany().HasForeignKey(s => s.AdmissionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.LeadSurgeonDoctor).WithMany().HasForeignKey(s => s.LeadSurgeonDoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.AnesthetistDoctor).WithMany().HasForeignKey(s => s.AnesthetistDoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Blood Bank Configurations ====================

public sealed class BloodDonorConfiguration : IEntityTypeConfiguration<BloodDonor>
{
    public void Configure(EntityTypeBuilder<BloodDonor> builder)
    {
        builder.ToTable("BloodDonors");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.DonorNumber).IsRequired().HasMaxLength(64);
        builder.Property(d => d.FullName).IsRequired().HasMaxLength(150);
        builder.Property(d => d.BloodGroup).IsRequired().HasMaxLength(10);
        builder.Property(d => d.Gender).IsRequired().HasMaxLength(30);
        builder.Property(d => d.Phone).IsRequired().HasMaxLength(30);
        builder.Property(d => d.Email).HasMaxLength(200);
        builder.Property(d => d.EligibilityNotes).HasMaxLength(500);
        builder.Property(d => d.CreatedBy).HasMaxLength(128);
        builder.Property(d => d.UpdatedBy).HasMaxLength(128);
        builder.Property(d => d.DeletedBy).HasMaxLength(128);
        builder.Property(d => d.RowVersion).IsRowVersion();

        builder.HasIndex(d => new { d.HospitalId, d.DonorNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(d => d.Hospital).WithMany().HasForeignKey(d => d.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BloodBagInventoryConfiguration : IEntityTypeConfiguration<BloodBagInventory>
{
    public void Configure(EntityTypeBuilder<BloodBagInventory> builder)
    {
        builder.ToTable("BloodBagInventories");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.BagNumber).IsRequired().HasMaxLength(50);
        builder.Property(b => b.BloodGroup).IsRequired().HasMaxLength(10);
        builder.Property(b => b.ComponentType).IsRequired().HasMaxLength(80);
        builder.Property(b => b.CreatedBy).HasMaxLength(128);
        builder.Property(b => b.UpdatedBy).HasMaxLength(128);
        builder.Property(b => b.DeletedBy).HasMaxLength(128);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => new { b.HospitalId, b.BagNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(b => new { b.HospitalId, b.BranchId, b.BloodGroup, b.Status, b.ExpiryDate });

        builder.HasOne(b => b.Hospital).WithMany().HasForeignKey(b => b.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Branch).WithMany().HasForeignKey(b => b.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.BloodDonor).WithMany().HasForeignKey(b => b.BloodDonorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BloodTransfusionRecordConfiguration : IEntityTypeConfiguration<BloodTransfusionRecord>
{
    public void Configure(EntityTypeBuilder<BloodTransfusionRecord> builder)
    {
        builder.ToTable("BloodTransfusionRecords");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.IssueNumber).IsRequired().HasMaxLength(64);
        builder.Property(t => t.CrossMatchStatus).IsRequired().HasMaxLength(40);
        builder.Property(t => t.CrossMatchVerifiedBy).HasMaxLength(128);
        builder.Property(t => t.TransfusionReactionNotes).HasMaxLength(1000);
        builder.Property(t => t.CreatedBy).HasMaxLength(128);
        builder.Property(t => t.UpdatedBy).HasMaxLength(128);
        builder.Property(t => t.DeletedBy).HasMaxLength(128);
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.HasIndex(t => new { t.HospitalId, t.IssueNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(t => t.Hospital).WithMany().HasForeignKey(t => t.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Branch).WithMany().HasForeignKey(t => t.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.BloodBagInventory).WithMany().HasForeignKey(t => t.BloodBagInventoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Patient).WithMany().HasForeignKey(t => t.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Admission).WithMany().HasForeignKey(t => t.AdmissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== HR & Payroll Configurations ====================

public sealed class StaffLeaveRequestConfiguration : IEntityTypeConfiguration<StaffLeaveRequest>
{
    public void Configure(EntityTypeBuilder<StaffLeaveRequest> builder)
    {
        builder.ToTable("StaffLeaveRequests");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Reason).IsRequired().HasMaxLength(500);
        builder.Property(l => l.DecidedBy).HasMaxLength(128);
        builder.Property(l => l.DecisionNotes).HasMaxLength(500);
        builder.Property(l => l.CreatedBy).HasMaxLength(128);
        builder.Property(l => l.UpdatedBy).HasMaxLength(128);
        builder.Property(l => l.DeletedBy).HasMaxLength(128);
        builder.Property(l => l.RowVersion).IsRowVersion();

        builder.HasIndex(l => new { l.HospitalId, l.StaffMemberId, l.StartDate });
        builder.HasOne(l => l.Hospital).WithMany().HasForeignKey(l => l.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.Branch).WithMany().HasForeignKey(l => l.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.StaffMember).WithMany().HasForeignKey(l => l.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SalaryStructureConfiguration : IEntityTypeConfiguration<SalaryStructure>
{
    public void Configure(EntityTypeBuilder<SalaryStructure> builder)
    {
        builder.ToTable("SalaryStructures");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.BasicSalary).HasPrecision(18, 2);
        builder.Property(s => s.HraAllowance).HasPrecision(18, 2);
        builder.Property(s => s.MedicalAllowance).HasPrecision(18, 2);
        builder.Property(s => s.OtherAllowances).HasPrecision(18, 2);
        builder.Property(s => s.TaxDeduction).HasPrecision(18, 2);
        builder.Property(s => s.PfDeduction).HasPrecision(18, 2);
        builder.Property(s => s.NetMonthlyPay).HasPrecision(18, 2);
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.UpdatedBy).HasMaxLength(128);
        builder.Property(s => s.DeletedBy).HasMaxLength(128);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => new { s.HospitalId, s.StaffMemberId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(s => s.Hospital).WithMany().HasForeignKey(s => s.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.StaffMember).WithMany().HasForeignKey(s => s.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.ToTable("PayrollRuns");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.PayrollNumber).IsRequired().HasMaxLength(64);
        builder.Property(p => p.TotalGrossPay).HasPrecision(18, 2);
        builder.Property(p => p.TotalDeductions).HasPrecision(18, 2);
        builder.Property(p => p.TotalNetPay).HasPrecision(18, 2);
        builder.Property(p => p.ProcessedBy).HasMaxLength(128);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.PayrollNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Branch).WithMany().HasForeignKey(p => p.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayslipConfiguration : IEntityTypeConfiguration<Payslip>
{
    public void Configure(EntityTypeBuilder<Payslip> builder)
    {
        builder.ToTable("Payslips");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.GrossEarnings).HasPrecision(18, 2);
        builder.Property(p => p.TotalDeductions).HasPrecision(18, 2);
        builder.Property(p => p.NetPay).HasPrecision(18, 2);

        builder.HasOne(p => p.PayrollRun).WithMany(r => r.Payslips).HasForeignKey(p => p.PayrollRunId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.StaffMember).WithMany().HasForeignKey(p => p.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Operations, Telemedicine & Portal Configurations ====================

public sealed class AmbulanceVehicleConfiguration : IEntityTypeConfiguration<AmbulanceVehicle>
{
    public void Configure(EntityTypeBuilder<AmbulanceVehicle> builder)
    {
        builder.ToTable("AmbulanceVehicles");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.VehicleNumber).IsRequired().HasMaxLength(40);
        builder.Property(v => v.VehicleType).IsRequired().HasMaxLength(60);
        builder.Property(v => v.DriverName).HasMaxLength(120);
        builder.Property(v => v.DriverPhone).HasMaxLength(30);
        builder.Property(v => v.CreatedBy).HasMaxLength(128);
        builder.Property(v => v.UpdatedBy).HasMaxLength(128);
        builder.Property(v => v.DeletedBy).HasMaxLength(128);
        builder.Property(v => v.RowVersion).IsRowVersion();

        builder.HasIndex(v => new { v.HospitalId, v.VehicleNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(v => v.Hospital).WithMany().HasForeignKey(v => v.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(v => v.Branch).WithMany().HasForeignKey(v => v.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AmbulanceTripConfiguration : IEntityTypeConfiguration<AmbulanceTrip>
{
    public void Configure(EntityTypeBuilder<AmbulanceTrip> builder)
    {
        builder.ToTable("AmbulanceTrips");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TripNumber).IsRequired().HasMaxLength(64);
        builder.Property(t => t.PickupLocation).IsRequired().HasMaxLength(300);
        builder.Property(t => t.DropLocation).IsRequired().HasMaxLength(300);
        builder.Property(t => t.EmergencyContact).HasMaxLength(100);
        builder.Property(t => t.Notes).HasMaxLength(500);
        builder.Property(t => t.CreatedBy).HasMaxLength(128);
        builder.Property(t => t.UpdatedBy).HasMaxLength(128);
        builder.Property(t => t.DeletedBy).HasMaxLength(128);
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.HasIndex(t => new { t.HospitalId, t.TripNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(t => t.Hospital).WithMany().HasForeignKey(t => t.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Branch).WithMany().HasForeignKey(t => t.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.AmbulanceVehicle).WithMany().HasForeignKey(t => t.AmbulanceVehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Patient).WithMany().HasForeignKey(t => t.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class FacilityEquipmentConfiguration : IEntityTypeConfiguration<FacilityEquipment>
{
    public void Configure(EntityTypeBuilder<FacilityEquipment> builder)
    {
        builder.ToTable("FacilityEquipments");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.AssetCode).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Category).IsRequired().HasMaxLength(80);
        builder.Property(e => e.SerialNumber).HasMaxLength(100);
        builder.Property(e => e.CreatedBy).HasMaxLength(128);
        builder.Property(e => e.UpdatedBy).HasMaxLength(128);
        builder.Property(e => e.DeletedBy).HasMaxLength(128);
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.HasIndex(e => new { e.HospitalId, e.AssetCode }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(e => e.Hospital).WithMany().HasForeignKey(e => e.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MaintenanceTicketConfiguration : IEntityTypeConfiguration<MaintenanceTicket>
{
    public void Configure(EntityTypeBuilder<MaintenanceTicket> builder)
    {
        builder.ToTable("MaintenanceTickets");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.TicketNumber).IsRequired().HasMaxLength(64);
        builder.Property(m => m.Title).IsRequired().HasMaxLength(200);
        builder.Property(m => m.Description).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.Priority).IsRequired().HasMaxLength(40);
        builder.Property(m => m.ResolutionNotes).HasMaxLength(1000);
        builder.Property(m => m.AssignedTo).HasMaxLength(128);
        builder.Property(m => m.CreatedBy).HasMaxLength(128);
        builder.Property(m => m.UpdatedBy).HasMaxLength(128);
        builder.Property(m => m.DeletedBy).HasMaxLength(128);
        builder.Property(m => m.RowVersion).IsRowVersion();

        builder.HasIndex(m => new { m.HospitalId, m.TicketNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(m => m.Hospital).WithMany().HasForeignKey(m => m.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Branch).WithMany().HasForeignKey(m => m.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.FacilityEquipment).WithMany().HasForeignKey(m => m.FacilityEquipmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BiomedicalWasteLogConfiguration : IEntityTypeConfiguration<BiomedicalWasteLog>
{
    public void Configure(EntityTypeBuilder<BiomedicalWasteLog> builder)
    {
        builder.ToTable("BiomedicalWasteLogs");
        builder.HasKey(w => w.Id);
        builder.Property(w => w.ManifestNumber).IsRequired().HasMaxLength(64);
        builder.Property(w => w.WasteCategory).IsRequired().HasMaxLength(100);
        builder.Property(w => w.WeightKg).HasPrecision(10, 2);
        builder.Property(w => w.DisposedByVendor).IsRequired().HasMaxLength(200);
        builder.Property(w => w.Notes).HasMaxLength(500);
        builder.Property(w => w.CreatedBy).HasMaxLength(128);
        builder.Property(w => w.UpdatedBy).HasMaxLength(128);
        builder.Property(w => w.DeletedBy).HasMaxLength(128);
        builder.Property(w => w.RowVersion).IsRowVersion();

        builder.HasIndex(w => new { w.HospitalId, w.ManifestNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(w => w.Hospital).WithMany().HasForeignKey(w => w.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(w => w.Branch).WithMany().HasForeignKey(w => w.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TelemedicineSessionConfiguration : IEntityTypeConfiguration<TelemedicineSession>
{
    public void Configure(EntityTypeBuilder<TelemedicineSession> builder)
    {
        builder.ToTable("TelemedicineSessions");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.SessionNumber).IsRequired().HasMaxLength(64);
        builder.Property(t => t.VideoProvider).IsRequired().HasMaxLength(80);
        builder.Property(t => t.MeetingJoinUrl).IsRequired().HasMaxLength(400);
        builder.Property(t => t.ClinicalNotes).HasMaxLength(2000);
        builder.Property(t => t.CreatedBy).HasMaxLength(128);
        builder.Property(t => t.UpdatedBy).HasMaxLength(128);
        builder.Property(t => t.DeletedBy).HasMaxLength(128);
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.HasIndex(t => new { t.HospitalId, t.SessionNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(t => t.Hospital).WithMany().HasForeignKey(t => t.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Branch).WithMany().HasForeignKey(t => t.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Appointment).WithMany().HasForeignKey(t => t.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Patient).WithMany().HasForeignKey(t => t.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Doctor).WithMany().HasForeignKey(t => t.DoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PatientFeedbackConfiguration : IEntityTypeConfiguration<PatientFeedback>
{
    public void Configure(EntityTypeBuilder<PatientFeedback> builder)
    {
        builder.ToTable("PatientFeedbacks");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Category).IsRequired().HasMaxLength(80);
        builder.Property(f => f.Comments).IsRequired().HasMaxLength(1000);
        builder.Property(f => f.CreatedBy).HasMaxLength(128);
        builder.Property(f => f.UpdatedBy).HasMaxLength(128);
        builder.Property(f => f.DeletedBy).HasMaxLength(128);
        builder.Property(f => f.RowVersion).IsRowVersion();

        builder.HasIndex(f => new { f.HospitalId, f.PatientId, f.SubmittedAtUtc });
        builder.HasOne(f => f.Hospital).WithMany().HasForeignKey(f => f.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(f => f.Patient).WithMany().HasForeignKey(f => f.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}
