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
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Interfaces;

/// <summary>
/// Abstraction over the HMS relational database context for Application use cases.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<SystemSetting> SystemSettings { get; }
    DbSet<FeatureFlag> FeatureFlags { get; }
    DbSet<ErrorLog> ErrorLogs { get; }

    DbSet<AppUser> Users { get; }
    DbSet<AppRole> Roles { get; }
    DbSet<AppUserRole> UserRoles { get; }
    DbSet<PermissionGroup> PermissionGroups { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserPermission> UserPermissions { get; }
    DbSet<UserHospitalAssignment> UserHospitalAssignments { get; }
    DbSet<UserBranchAssignment> UserBranchAssignments { get; }
    DbSet<UserDepartmentAssignment> UserDepartmentAssignments { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuthenticationLog> AuthenticationLogs { get; }
    DbSet<AuditLog> AuditLogs { get; }

    // Phase 3 Hospital Foundation
    DbSet<MasterDataCategory> MasterDataCategories { get; }
    DbSet<MasterDataValue> MasterDataValues { get; }
    DbSet<NumberSequence> NumberSequences { get; }
    DbSet<Hospital> Hospitals { get; }
    DbSet<HospitalBranch> HospitalBranches { get; }
    DbSet<Department> Departments { get; }
    DbSet<Doctor> Doctors { get; }
    DbSet<DoctorDepartment> DoctorDepartments { get; }
    DbSet<StaffMember> StaffMembers { get; }
    DbSet<Patient> Patients { get; }
    DbSet<PatientAddress> PatientAddresses { get; }
    DbSet<PatientContact> PatientContacts { get; }
    DbSet<PatientDuplicateReview> PatientDuplicateReviews { get; }

    // Phase 4 OPD & Appointments
    DbSet<DoctorAvailability> DoctorAvailabilities { get; }
    DbSet<DoctorUnavailablePeriod> DoctorUnavailablePeriods { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<AppointmentStatusHistory> AppointmentStatusHistories { get; }
    DbSet<OpdRegistration> OpdRegistrations { get; }
    DbSet<OpdQueue> OpdQueues { get; }
    DbSet<OpdQueueHistory> OpdQueueHistories { get; }
    DbSet<Consultation> Consultations { get; }
    DbSet<ConsultationVitals> ConsultationVitals { get; }

    // Phase 5 Clinical EMR, Prescriptions, IPD, Beds, Nursing & Emergency
    DbSet<PatientAllergy> PatientAllergies { get; }
    DbSet<ClinicalRecord> ClinicalRecords { get; }
    DbSet<ClinicalRecordVersion> ClinicalRecordVersions { get; }
    DbSet<Prescription> Prescriptions { get; }
    DbSet<PrescriptionItem> PrescriptionItems { get; }
    DbSet<Ward> Wards { get; }
    DbSet<Room> Rooms { get; }
    DbSet<Bed> Beds { get; }
    DbSet<Admission> Admissions { get; }
    DbSet<BedAssignment> BedAssignments { get; }
    DbSet<IpdProgressNote> IpdProgressNotes { get; }
    DbSet<DischargeSummary> DischargeSummaries { get; }
    DbSet<NursingAssignment> NursingAssignments { get; }
    DbSet<NursingVitalRecord> NursingVitalRecords { get; }
    DbSet<NursingNote> NursingNotes { get; }
    DbSet<MedicationAdministrationRecord> MedicationAdministrationRecords { get; }
    DbSet<EmergencyCase> EmergencyCases { get; }
    DbSet<TriageAssessment> TriageAssessments { get; }

    // Phase 6 Diagnostics (LIS & Radiology)
    DbSet<LabTestMaster> LabTestMasters { get; }
    DbSet<LabTestProfile> LabTestProfiles { get; }
    DbSet<LabTestProfileItem> LabTestProfileItems { get; }
    DbSet<LabOrder> LabOrders { get; }
    DbSet<LabOrderItem> LabOrderItems { get; }
    DbSet<LabCriticalAlert> LabCriticalAlerts { get; }
    DbSet<RadiologyServiceMaster> RadiologyServiceMasters { get; }
    DbSet<RadiologyOrder> RadiologyOrders { get; }
    DbSet<RadiologyReport> RadiologyReports { get; }

    // Phase 7 Pharmacy & Inventory
    DbSet<Medicine> Medicines { get; }
    DbSet<MedicineBatch> MedicineBatches { get; }
    DbSet<PharmacySale> PharmacySales { get; }
    DbSet<PharmacySaleItem> PharmacySaleItems { get; }
    DbSet<PharmacyReturn> PharmacyReturns { get; }
    DbSet<PharmacyReturnItem> PharmacyReturnItems { get; }
    DbSet<PharmacyStockLedger> PharmacyStockLedgers { get; }

    DbSet<Supplier> Suppliers { get; }
    DbSet<InventoryItem> InventoryItems { get; }
    DbSet<InventoryStockBalance> InventoryStockBalances { get; }
    DbSet<StockRequisition> StockRequisitions { get; }
    DbSet<StockRequisitionItem> StockRequisitionItems { get; }
    DbSet<PurchaseOrder> PurchaseOrders { get; }
    DbSet<PurchaseOrderItem> PurchaseOrderItems { get; }
    DbSet<GoodsReceiptNote> GoodsReceiptNotes { get; }
    DbSet<GoodsReceiptItem> GoodsReceiptItems { get; }
    DbSet<StockMovementLedger> StockMovementLedgers { get; }

    // Phase 8 Billing, Insurance & Accounts
    DbSet<TaxConfiguration> TaxConfigurations { get; }
    DbSet<BillingPackage> BillingPackages { get; }
    DbSet<BillingPackageItem> BillingPackageItems { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<InvoiceItem> InvoiceItems { get; }
    DbSet<PatientDeposit> PatientDeposits { get; }
    DbSet<PaymentTransaction> PaymentTransactions { get; }
    DbSet<InsuranceProvider> InsuranceProviders { get; }
    DbSet<PatientInsurancePolicy> PatientInsurancePolicies { get; }
    DbSet<InsuranceClaim> InsuranceClaims { get; }
    DbSet<Account> Accounts { get; }
    DbSet<JournalEntry> JournalEntries { get; }
    DbSet<JournalEntryLine> JournalEntryLines { get; }

    // Phase 9 OT, Blood Bank, HR/Payroll, Ambulance, Maintenance, Telemedicine & Portal
    DbSet<OperatingTheatre> OperatingTheatres { get; }
    DbSet<SurgerySchedule> SurgerySchedules { get; }
    DbSet<BloodDonor> BloodDonors { get; }
    DbSet<BloodBagInventory> BloodBagInventories { get; }
    DbSet<BloodTransfusionRecord> BloodTransfusionRecords { get; }
    DbSet<StaffLeaveRequest> StaffLeaveRequests { get; }
    DbSet<SalaryStructure> SalaryStructures { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<Payslip> Payslips { get; }
    DbSet<AmbulanceVehicle> AmbulanceVehicles { get; }
    DbSet<AmbulanceTrip> AmbulanceTrips { get; }
    DbSet<FacilityEquipment> FacilityEquipments { get; }
    DbSet<MaintenanceTicket> MaintenanceTickets { get; }
    DbSet<BiomedicalWasteLog> BiomedicalWasteLogs { get; }
    DbSet<TelemedicineSession> TelemedicineSessions { get; }
    DbSet<PatientFeedback> PatientFeedbacks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Executes atomic multi-table operations inside a serializable database transaction with execution strategy retry.
/// </summary>
public interface ITransactionExecutor
{
    Task<T> ExecuteSerializableAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default);
    Task ExecuteSerializableAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}

/// <summary>
/// Provides the authenticated caller identity, roles, and hospital/branch/department scopes.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    Guid? UserGuidId { get; }
    string? UserName { get; }
    Guid? HospitalId { get; }
    Guid? BranchId { get; }
    Guid? DepartmentId { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlyCollection<Guid> AssignedHospitalIds { get; }
    IReadOnlyCollection<Guid> AssignedBranchIds { get; }
    IReadOnlyCollection<Guid> AssignedDepartmentIds { get; }
    bool IsSuperAdmin { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
    string? TraceId { get; }
    bool IsAuthenticated { get; }
}

/// <summary>
/// Abstraction over system clock to enforce UTC timestamps and deterministic testing.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

/// <summary>
/// Persists unhandled or critical diagnostic exceptions safely without leaking secrets.
/// </summary>
public interface IErrorLogService
{
    Task LogAsync(
        string traceId,
        string? requestPath,
        string? httpMethod,
        int statusCode,
        Exception exception,
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Queries live database connectivity and metadata for health diagnostics.
/// </summary>
public interface IDatabaseHealthService
{
    Task<DTOs.DatabaseHealthDto> CheckAsync(CancellationToken cancellationToken = default);
}
