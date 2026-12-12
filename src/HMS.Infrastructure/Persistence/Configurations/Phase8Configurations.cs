using HMS.Domain.Entities.Accounts;
using HMS.Domain.Entities.Billing;
using HMS.Domain.Entities.Insurance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

// ==================== Billing Configurations ====================

public sealed class TaxConfigurationEntityConfiguration : IEntityTypeConfiguration<TaxConfiguration>
{
    public void Configure(EntityTypeBuilder<TaxConfiguration> builder)
    {
        builder.ToTable("TaxConfigurations");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Code).IsRequired().HasMaxLength(40);
        builder.Property(t => t.Name).IsRequired().HasMaxLength(150);
        builder.Property(t => t.RatePercentage).HasPrecision(6, 3);
        builder.Property(t => t.CreatedBy).HasMaxLength(128);
        builder.Property(t => t.UpdatedBy).HasMaxLength(128);
        builder.Property(t => t.DeletedBy).HasMaxLength(128);
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.HasIndex(t => new { t.HospitalId, t.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(t => t.Hospital).WithMany().HasForeignKey(t => t.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BillingPackageConfiguration : IEntityTypeConfiguration<BillingPackage>
{
    public void Configure(EntityTypeBuilder<BillingPackage> builder)
    {
        builder.ToTable("BillingPackages");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code).IsRequired().HasMaxLength(40);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.PackagePrice).HasPrecision(18, 2);
        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.TaxConfiguration).WithMany().HasForeignKey(p => p.TaxConfigurationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BillingPackageItemConfiguration : IEntityTypeConfiguration<BillingPackageItem>
{
    public void Configure(EntityTypeBuilder<BillingPackageItem> builder)
    {
        builder.ToTable("BillingPackageItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.ServiceCode).IsRequired().HasMaxLength(40);
        builder.Property(i => i.Description).IsRequired().HasMaxLength(250);
        builder.Property(i => i.AllocatedAmount).HasPrecision(18, 2);

        builder.HasOne(i => i.BillingPackage).WithMany(p => p.Items).HasForeignKey(i => i.BillingPackageId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(64);
        builder.Property(i => i.SubTotal).HasPrecision(18, 2);
        builder.Property(i => i.DiscountAmount).HasPrecision(18, 2);
        builder.Property(i => i.TaxAmount).HasPrecision(18, 2);
        builder.Property(i => i.TotalAmount).HasPrecision(18, 2);
        builder.Property(i => i.PaidAmount).HasPrecision(18, 2);
        builder.Property(i => i.RefundedAmount).HasPrecision(18, 2);
        builder.Property(i => i.BalanceDue).HasPrecision(18, 2);
        builder.Property(i => i.ApprovedBy).HasMaxLength(128);
        builder.Property(i => i.DiscountApprovedBy).HasMaxLength(128);
        builder.Property(i => i.CancellationReason).HasMaxLength(500);
        builder.Property(i => i.Notes).HasMaxLength(1000);
        builder.Property(i => i.CreatedBy).HasMaxLength(128);
        builder.Property(i => i.UpdatedBy).HasMaxLength(128);
        builder.Property(i => i.DeletedBy).HasMaxLength(128);
        builder.Property(i => i.RowVersion).IsRowVersion();

        builder.HasIndex(i => new { i.HospitalId, i.InvoiceNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(i => new { i.HospitalId, i.BranchId, i.PatientId, i.Status, i.InvoiceDateUtc });

        builder.HasOne(i => i.Hospital).WithMany().HasForeignKey(i => i.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Branch).WithMany().HasForeignKey(i => i.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Patient).WithMany().HasForeignKey(i => i.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.OpdRegistration).WithMany().HasForeignKey(i => i.OpdRegistrationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Admission).WithMany().HasForeignKey(i => i.AdmissionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.PharmacySale).WithMany().HasForeignKey(i => i.PharmacySaleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.LabOrder).WithMany().HasForeignKey(i => i.LabOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.RadiologyOrder).WithMany().HasForeignKey(i => i.RadiologyOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.BillingPackage).WithMany().HasForeignKey(i => i.BillingPackageId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InvoiceItemConfiguration : IEntityTypeConfiguration<InvoiceItem>
{
    public void Configure(EntityTypeBuilder<InvoiceItem> builder)
    {
        builder.ToTable("InvoiceItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.ServiceType).IsRequired().HasMaxLength(60);
        builder.Property(i => i.ServiceCode).IsRequired().HasMaxLength(64);
        builder.Property(i => i.Description).IsRequired().HasMaxLength(250);
        builder.Property(i => i.Quantity).HasPrecision(18, 2);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.TaxRatePercentage).HasPrecision(6, 3);
        builder.Property(i => i.TaxAmount).HasPrecision(18, 2);
        builder.Property(i => i.DiscountAmount).HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasPrecision(18, 2);

        builder.HasOne(i => i.Invoice).WithMany(v => v.Items).HasForeignKey(i => i.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PatientDepositConfiguration : IEntityTypeConfiguration<PatientDeposit>
{
    public void Configure(EntityTypeBuilder<PatientDeposit> builder)
    {
        builder.ToTable("PatientDeposits");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.DepositNumber).IsRequired().HasMaxLength(64);
        builder.Property(d => d.InitialAmount).HasPrecision(18, 2);
        builder.Property(d => d.RemainingBalance).HasPrecision(18, 2);
        builder.Property(d => d.ReferenceNumber).HasMaxLength(128);
        builder.Property(d => d.ReceivedBy).HasMaxLength(128);
        builder.Property(d => d.Notes).HasMaxLength(500);
        builder.Property(d => d.CreatedBy).HasMaxLength(128);
        builder.Property(d => d.UpdatedBy).HasMaxLength(128);
        builder.Property(d => d.DeletedBy).HasMaxLength(128);
        builder.Property(d => d.RowVersion).IsRowVersion();

        builder.HasIndex(d => new { d.HospitalId, d.DepositNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(d => new { d.HospitalId, d.PatientId, d.RemainingBalance });

        builder.HasOne(d => d.Hospital).WithMany().HasForeignKey(d => d.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Branch).WithMany().HasForeignKey(d => d.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Patient).WithMany().HasForeignKey(d => d.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Admission).WithMany().HasForeignKey(d => d.AdmissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.ReceiptNumber).IsRequired().HasMaxLength(64);
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.ReferenceNumber).HasMaxLength(128);
        builder.Property(p => p.Notes).HasMaxLength(500);
        builder.Property(p => p.ProcessedBy).HasMaxLength(128);
        builder.Property(p => p.ApprovedBy).HasMaxLength(128);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.ReceiptNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(p => new { p.HospitalId, p.InvoiceId, p.TransactionDateUtc });

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Branch).WithMany().HasForeignKey(p => p.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Invoice).WithMany(i => i.Payments).HasForeignKey(p => p.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Patient).WithMany().HasForeignKey(p => p.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.PatientDeposit).WithMany().HasForeignKey(p => p.PatientDepositId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Insurance Configurations ====================

public sealed class InsuranceProviderConfiguration : IEntityTypeConfiguration<InsuranceProvider>
{
    public void Configure(EntityTypeBuilder<InsuranceProvider> builder)
    {
        builder.ToTable("InsuranceProviders");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code).IsRequired().HasMaxLength(40);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.ProviderType).IsRequired().HasMaxLength(80);
        builder.Property(p => p.ContactPerson).HasMaxLength(150);
        builder.Property(p => p.Phone).HasMaxLength(40);
        builder.Property(p => p.Email).HasMaxLength(200);
        builder.Property(p => p.PolicyTerms).HasMaxLength(500);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PatientInsurancePolicyConfiguration : IEntityTypeConfiguration<PatientInsurancePolicy>
{
    public void Configure(EntityTypeBuilder<PatientInsurancePolicy> builder)
    {
        builder.ToTable("PatientInsurancePolicies");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PolicyNumber).IsRequired().HasMaxLength(80);
        builder.Property(p => p.GroupNumber).HasMaxLength(80);
        builder.Property(p => p.MemberId).HasMaxLength(80);
        builder.Property(p => p.CoverageLimit).HasPrecision(18, 2);
        builder.Property(p => p.CopayPercentage).HasPrecision(5, 2);
        builder.Property(p => p.VerifiedBy).HasMaxLength(128);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.PatientId, p.PolicyNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Patient).WithMany().HasForeignKey(p => p.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.InsuranceProvider).WithMany().HasForeignKey(p => p.InsuranceProviderId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InsuranceClaimConfiguration : IEntityTypeConfiguration<InsuranceClaim>
{
    public void Configure(EntityTypeBuilder<InsuranceClaim> builder)
    {
        builder.ToTable("InsuranceClaims");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.ClaimNumber).IsRequired().HasMaxLength(64);
        builder.Property(c => c.RequestedAmount).HasPrecision(18, 2);
        builder.Property(c => c.ApprovedAmount).HasPrecision(18, 2);
        builder.Property(c => c.SettledAmount).HasPrecision(18, 2);
        builder.Property(c => c.PreAuthCode).HasMaxLength(80);
        builder.Property(c => c.QueryNotes).HasMaxLength(500);
        builder.Property(c => c.DenialReason).HasMaxLength(500);
        builder.Property(c => c.ApprovedBy).HasMaxLength(128);
        builder.Property(c => c.Notes).HasMaxLength(1000);
        builder.Property(c => c.CreatedBy).HasMaxLength(128);
        builder.Property(c => c.UpdatedBy).HasMaxLength(128);
        builder.Property(c => c.DeletedBy).HasMaxLength(128);
        builder.Property(c => c.RowVersion).IsRowVersion();

        builder.HasIndex(c => new { c.HospitalId, c.ClaimNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(c => new { c.HospitalId, c.BranchId, c.Status, c.SubmittedAtUtc });

        builder.HasOne(c => c.Hospital).WithMany().HasForeignKey(c => c.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Branch).WithMany().HasForeignKey(c => c.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Patient).WithMany().HasForeignKey(c => c.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.PatientInsurancePolicy).WithMany().HasForeignKey(c => c.PatientInsurancePolicyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Invoice).WithMany().HasForeignKey(c => c.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Admission).WithMany().HasForeignKey(c => c.AdmissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Accounts Configurations ====================

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Code).IsRequired().HasMaxLength(40);
        builder.Property(a => a.Name).IsRequired().HasMaxLength(200);
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);
        builder.Property(a => a.DeletedBy).HasMaxLength(128);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasIndex(a => new { a.HospitalId, a.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(a => a.Hospital).WithMany().HasForeignKey(a => a.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.ParentAccount).WithMany().HasForeignKey(a => a.ParentAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("JournalEntries");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.JournalNumber).IsRequired().HasMaxLength(64);
        builder.Property(j => j.ReferenceType).HasMaxLength(60);
        builder.Property(j => j.ReferenceNumber).HasMaxLength(64);
        builder.Property(j => j.Description).IsRequired().HasMaxLength(500);
        builder.Property(j => j.TotalDebit).HasPrecision(18, 2);
        builder.Property(j => j.TotalCredit).HasPrecision(18, 2);
        builder.Property(j => j.PostedBy).HasMaxLength(128);
        builder.Property(j => j.CreatedBy).HasMaxLength(128);
        builder.Property(j => j.UpdatedBy).HasMaxLength(128);
        builder.Property(j => j.DeletedBy).HasMaxLength(128);
        builder.Property(j => j.RowVersion).IsRowVersion();

        builder.HasIndex(j => new { j.HospitalId, j.JournalNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(j => new { j.HospitalId, j.EntryDateUtc, j.ReferenceType });

        builder.HasOne(j => j.Hospital).WithMany().HasForeignKey(j => j.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(j => j.Branch).WithMany().HasForeignKey(j => j.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class JournalEntryLineConfiguration : IEntityTypeConfiguration<JournalEntryLine>
{
    public void Configure(EntityTypeBuilder<JournalEntryLine> builder)
    {
        builder.ToTable("JournalEntryLines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.DebitAmount).HasPrecision(18, 2);
        builder.Property(l => l.CreditAmount).HasPrecision(18, 2);
        builder.Property(l => l.Description).HasMaxLength(300);

        builder.HasOne(l => l.JournalEntry).WithMany(j => j.Lines).HasForeignKey(l => l.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.Account).WithMany().HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
