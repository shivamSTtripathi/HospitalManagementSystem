using System.Linq.Expressions;
using HMS.Application.Interfaces;
using HMS.Domain.Common;
using HMS.Domain.Entities;
using HMS.Domain.Entities.Accounts;
using HMS.Domain.Entities.Billing;
using HMS.Domain.Entities.BloodBank;
using HMS.Domain.Entities.Clinical;
using HMS.Domain.Entities.Diagnostics;
using HMS.Domain.Entities.Hr;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Entities.Insurance;
using HMS.Domain.Entities.Inventory;
using HMS.Domain.Entities.MasterData;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Entities.Operations;
using HMS.Domain.Entities.OperationTheatre;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Pharmacy;
using HMS.Domain.Entities.Staff;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HMS.Infrastructure.Persistence;

/// <summary>
/// Primary Entity Framework Core database context for the Enterprise HMS Modular Monolith.
/// Preserves Phase 1 schema while integrating ASP.NET Core Identity and granular RBAC entities.
/// </summary>
public sealed class HmsDbContext
    : IdentityDbContext<
        AppUser,
        AppRole,
        Guid,
        IdentityUserClaim<Guid>,
        AppUserRole,
        IdentityUserLogin<Guid>,
        IdentityRoleClaim<Guid>,
        IdentityUserToken<Guid>>,
      IApplicationDbContext
{
    private readonly ICurrentUserService? _currentUserService;
    private readonly IDateTimeProvider? _dateTimeProvider;

    public HmsDbContext(DbContextOptions<HmsDbContext> options) : base(options)
    {
    }

    public HmsDbContext(
        DbContextOptions<HmsDbContext> options,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider) : base(options)
    {
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
    }

    // Phase 1 Foundation
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();

    // Phase 2 Identity & RBAC
    public DbSet<PermissionGroup> PermissionGroups => Set<PermissionGroup>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<UserHospitalAssignment> UserHospitalAssignments => Set<UserHospitalAssignment>();
    public DbSet<UserBranchAssignment> UserBranchAssignments => Set<UserBranchAssignment>();
    public DbSet<UserDepartmentAssignment> UserDepartmentAssignments => Set<UserDepartmentAssignment>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuthenticationLog> AuthenticationLogs => Set<AuthenticationLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Phase 3 Hospital Foundation
    public DbSet<MasterDataCategory> MasterDataCategories => Set<MasterDataCategory>();
    public DbSet<MasterDataValue> MasterDataValues => Set<MasterDataValue>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();
    public DbSet<Hospital> Hospitals => Set<Hospital>();
    public DbSet<HospitalBranch> HospitalBranches => Set<HospitalBranch>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorDepartment> DoctorDepartments => Set<DoctorDepartment>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<PatientAddress> PatientAddresses => Set<PatientAddress>();
    public DbSet<PatientContact> PatientContacts => Set<PatientContact>();
    public DbSet<PatientDuplicateReview> PatientDuplicateReviews => Set<PatientDuplicateReview>();

    // Phase 4 OPD & Appointments
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<DoctorUnavailablePeriod> DoctorUnavailablePeriods => Set<DoctorUnavailablePeriod>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistories => Set<AppointmentStatusHistory>();
    public DbSet<OpdRegistration> OpdRegistrations => Set<OpdRegistration>();
    public DbSet<OpdQueue> OpdQueues => Set<OpdQueue>();
    public DbSet<OpdQueueHistory> OpdQueueHistories => Set<OpdQueueHistory>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<ConsultationVitals> ConsultationVitals => Set<ConsultationVitals>();

    // Phase 5 Clinical EMR, Prescriptions, Inpatient (IPD) & Emergency
    public DbSet<PatientAllergy> PatientAllergies => Set<PatientAllergy>();
    public DbSet<ClinicalRecord> ClinicalRecords => Set<ClinicalRecord>();
    public DbSet<ClinicalRecordVersion> ClinicalRecordVersions => Set<ClinicalRecordVersion>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<Ward> Wards => Set<Ward>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Bed> Beds => Set<Bed>();
    public DbSet<Admission> Admissions => Set<Admission>();
    public DbSet<BedAssignment> BedAssignments => Set<BedAssignment>();
    public DbSet<IpdProgressNote> IpdProgressNotes => Set<IpdProgressNote>();
    public DbSet<DischargeSummary> DischargeSummaries => Set<DischargeSummary>();
    public DbSet<NursingAssignment> NursingAssignments => Set<NursingAssignment>();
    public DbSet<NursingVitalRecord> NursingVitalRecords => Set<NursingVitalRecord>();
    public DbSet<NursingNote> NursingNotes => Set<NursingNote>();
    public DbSet<MedicationAdministrationRecord> MedicationAdministrationRecords => Set<MedicationAdministrationRecord>();
    public DbSet<EmergencyCase> EmergencyCases => Set<EmergencyCase>();
    public DbSet<TriageAssessment> TriageAssessments => Set<TriageAssessment>();

    // Phase 6 Diagnostics (LIS & Radiology)
    public DbSet<LabTestMaster> LabTestMasters => Set<LabTestMaster>();
    public DbSet<LabTestProfile> LabTestProfiles => Set<LabTestProfile>();
    public DbSet<LabTestProfileItem> LabTestProfileItems => Set<LabTestProfileItem>();
    public DbSet<LabOrder> LabOrders => Set<LabOrder>();
    public DbSet<LabOrderItem> LabOrderItems => Set<LabOrderItem>();
    public DbSet<LabCriticalAlert> LabCriticalAlerts => Set<LabCriticalAlert>();
    public DbSet<RadiologyServiceMaster> RadiologyServiceMasters => Set<RadiologyServiceMaster>();
    public DbSet<RadiologyOrder> RadiologyOrders => Set<RadiologyOrder>();
    public DbSet<RadiologyReport> RadiologyReports => Set<RadiologyReport>();

    // Phase 7 Pharmacy & Inventory
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<MedicineBatch> MedicineBatches => Set<MedicineBatch>();
    public DbSet<PharmacySale> PharmacySales => Set<PharmacySale>();
    public DbSet<PharmacySaleItem> PharmacySaleItems => Set<PharmacySaleItem>();
    public DbSet<PharmacyReturn> PharmacyReturns => Set<PharmacyReturn>();
    public DbSet<PharmacyReturnItem> PharmacyReturnItems => Set<PharmacyReturnItem>();
    public DbSet<PharmacyStockLedger> PharmacyStockLedgers => Set<PharmacyStockLedger>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryStockBalance> InventoryStockBalances => Set<InventoryStockBalance>();
    public DbSet<StockRequisition> StockRequisitions => Set<StockRequisition>();
    public DbSet<StockRequisitionItem> StockRequisitionItems => Set<StockRequisitionItem>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<GoodsReceiptNote> GoodsReceiptNotes => Set<GoodsReceiptNote>();
    public DbSet<GoodsReceiptItem> GoodsReceiptItems => Set<GoodsReceiptItem>();
    public DbSet<StockMovementLedger> StockMovementLedgers => Set<StockMovementLedger>();

    // Phase 8 Billing, Insurance & Accounts
    public DbSet<TaxConfiguration> TaxConfigurations => Set<TaxConfiguration>();
    public DbSet<BillingPackage> BillingPackages => Set<BillingPackage>();
    public DbSet<BillingPackageItem> BillingPackageItems => Set<BillingPackageItem>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<PatientDeposit> PatientDeposits => Set<PatientDeposit>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<InsuranceProvider> InsuranceProviders => Set<InsuranceProvider>();
    public DbSet<PatientInsurancePolicy> PatientInsurancePolicies => Set<PatientInsurancePolicy>();
    public DbSet<InsuranceClaim> InsuranceClaims => Set<InsuranceClaim>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();

    // Phase 9 OT, Blood Bank, HR/Payroll, Ambulance, Maintenance, Telemedicine & Portal
    public DbSet<OperatingTheatre> OperatingTheatres => Set<OperatingTheatre>();
    public DbSet<SurgerySchedule> SurgerySchedules => Set<SurgerySchedule>();
    public DbSet<BloodDonor> BloodDonors => Set<BloodDonor>();
    public DbSet<BloodBagInventory> BloodBagInventories => Set<BloodBagInventory>();
    public DbSet<BloodTransfusionRecord> BloodTransfusionRecords => Set<BloodTransfusionRecord>();
    public DbSet<StaffLeaveRequest> StaffLeaveRequests => Set<StaffLeaveRequest>();
    public DbSet<SalaryStructure> SalaryStructures => Set<SalaryStructure>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<AmbulanceVehicle> AmbulanceVehicles => Set<AmbulanceVehicle>();
    public DbSet<AmbulanceTrip> AmbulanceTrips => Set<AmbulanceTrip>();
    public DbSet<FacilityEquipment> FacilityEquipments => Set<FacilityEquipment>();
    public DbSet<MaintenanceTicket> MaintenanceTickets => Set<MaintenanceTicket>();
    public DbSet<BiomedicalWasteLog> BiomedicalWasteLogs => Set<BiomedicalWasteLog>();
    public DbSet<TelemedicineSession> TelemedicineSessions => Set<TelemedicineSession>();
    public DbSet<PatientFeedback> PatientFeedbacks => Set<PatientFeedback>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<decimal>()
            .HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Normalize ASP.NET Core Identity table names cleanly
        modelBuilder.Entity<AppUser>().ToTable("Users");
        modelBuilder.Entity<AppRole>().ToTable("Roles");
        modelBuilder.Entity<AppUserRole>().ToTable("UserRoles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HmsDbContext).Assembly);
        ApplySoftDeleteQueryFilters(modelBuilder);

        // Matching query filters on join/dependent entities referencing soft-deletable principals
        modelBuilder.Entity<AppUserRole>().HasQueryFilter(ur => !ur.User.IsDeleted && !ur.Role.IsDeleted);
        modelBuilder.Entity<RolePermission>().HasQueryFilter(rp => !rp.Role.IsDeleted && !rp.Permission.IsDeleted);
        modelBuilder.Entity<UserPermission>().HasQueryFilter(up => !up.User.IsDeleted && !up.Permission.IsDeleted);
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(rt => !rt.User.IsDeleted);
        modelBuilder.Entity<DoctorDepartment>().HasQueryFilter(dd => !dd.Doctor.IsDeleted && !dd.Department.IsDeleted);
        modelBuilder.Entity<AppointmentStatusHistory>().HasQueryFilter(h => !h.Appointment.IsDeleted);
        modelBuilder.Entity<OpdQueueHistory>().HasQueryFilter(h => !h.OpdQueue.IsDeleted);
        modelBuilder.Entity<ClinicalRecordVersion>().HasQueryFilter(v => !v.ClinicalRecord.IsDeleted);
        modelBuilder.Entity<PrescriptionItem>().HasQueryFilter(i => !i.Prescription.IsDeleted);
        modelBuilder.Entity<LabTestProfileItem>().HasQueryFilter(i => !i.LabTestProfile.IsDeleted && !i.LabTestMaster.IsDeleted);
        modelBuilder.Entity<PharmacySaleItem>().HasQueryFilter(i => !i.PharmacySale.IsDeleted && !i.Medicine.IsDeleted);
        modelBuilder.Entity<PharmacyReturnItem>().HasQueryFilter(i => !i.PharmacyReturn.IsDeleted);
        modelBuilder.Entity<StockRequisitionItem>().HasQueryFilter(i => !i.StockRequisition.IsDeleted && !i.InventoryItem.IsDeleted);
        modelBuilder.Entity<PurchaseOrderItem>().HasQueryFilter(i => !i.PurchaseOrder.IsDeleted && !i.InventoryItem.IsDeleted);
        modelBuilder.Entity<GoodsReceiptItem>().HasQueryFilter(i => !i.GoodsReceiptNote.IsDeleted && !i.InventoryItem.IsDeleted);
        modelBuilder.Entity<BillingPackageItem>().HasQueryFilter(i => !i.BillingPackage.IsDeleted);
        modelBuilder.Entity<InvoiceItem>().HasQueryFilter(i => !i.Invoice.IsDeleted);
        modelBuilder.Entity<JournalEntryLine>().HasQueryFilter(l => !l.JournalEntry.IsDeleted && !l.Account.IsDeleted);
        modelBuilder.Entity<Payslip>().HasQueryFilter(p => !p.PayrollRun.IsDeleted && !p.StaffMember.IsDeleted);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditMetadata();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditMetadata()
    {
        var utcNow = _dateTimeProvider?.UtcNow ?? DateTime.UtcNow;
        var actor = _currentUserService?.UserId ?? _currentUserService?.UserName ?? "system";

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAtUtc = utcNow;
                    entry.Entity.CreatedBy ??= actor;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAtUtc = utcNow;
                    entry.Entity.UpdatedBy = actor;
                    break;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.DeletedAtUtc = utcNow;
                entry.Entity.DeletedBy = actor;
            }
        }
    }

    private static void ApplySoftDeleteQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var isDeletedProp = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
            var filter = Expression.Lambda(Expression.Equal(isDeletedProp, Expression.Constant(false)), parameter);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }
    }
}
