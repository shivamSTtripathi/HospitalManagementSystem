using HMS.Domain.Constants;
using HMS.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HMS.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotently seeds all 18 permission groups, granular permissions, all 66 mandatory roles,
/// and least-privilege default role-permission mappings without creating user credentials.
/// </summary>
public static class RbacSeeder
{
    public static async Task SeedAsync(HmsDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        // 1. Seed PermissionGroups
        var existingGroups = await dbContext.PermissionGroups
            .IgnoreQueryFilters()
            .ToDictionaryAsync(g => g.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var groupDef in PermissionCatalog.Groups)
        {
            if (!existingGroups.ContainsKey(groupDef.Code))
            {
                var group = new PermissionGroup
                {
                    Code = groupDef.Code,
                    Name = groupDef.Name,
                    DisplayOrder = groupDef.DisplayOrder,
                    Description = groupDef.Description
                };
                dbContext.PermissionGroups.Add(group);
                existingGroups[group.Code] = group;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // 2. Seed Permissions
        var existingPermissions = await dbContext.Permissions
            .IgnoreQueryFilters()
            .ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var addedPermissions = 0;
        foreach (var permDef in PermissionCatalog.All)
        {
            if (!existingPermissions.ContainsKey(permDef.Code))
            {
                var group = existingGroups[permDef.GroupCode];
                var permission = new Permission
                {
                    PermissionGroupId = group.Id,
                    Code = permDef.Code,
                    Module = permDef.Module,
                    Resource = permDef.Resource,
                    Action = permDef.Action,
                    Description = permDef.Description,
                    IsSystemPermission = true,
                    IsPlatformOnly = permDef.IsPlatformOnly
                };
                dbContext.Permissions.Add(permission);
                existingPermissions[permission.Code] = permission;
                addedPermissions++;
            }
        }

        if (addedPermissions > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} granular permissions.", addedPermissions);
        }

        // 3. Seed all 66 Mandatory System Roles
        var existingRoles = await dbContext.Roles
            .IgnoreQueryFilters()
            .ToDictionaryAsync(r => r.Name!, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var addedRoles = 0;
        foreach (var roleDef in SystemRoleCatalog.All)
        {
            if (!existingRoles.ContainsKey(roleDef.Name))
            {
                var role = new AppRole
                {
                    Name = roleDef.Name,
                    NormalizedName = roleDef.Name.ToUpperInvariant(),
                    Description = roleDef.Description,
                    Category = roleDef.Category,
                    IsSystemRole = true,
                    IsPlatformRole = roleDef.IsPlatformRole,
                    HospitalId = null,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                dbContext.Roles.Add(role);
                existingRoles[role.Name] = role;
                addedRoles++;
            }
        }

        if (addedRoles > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} mandatory HMS system roles.", addedRoles);
        }

        // 4. Seed baseline RolePermissions idempotently (only adds missing default mappings for system roles)
        var existingMappings = await dbContext.RolePermissions
            .AsNoTracking()
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync(cancellationToken);

        var mappingSet = existingMappings
            .Select(m => (m.RoleId, m.PermissionId))
            .ToHashSet();

        var defaultMap = BuildDefaultRolePermissionMap();
        var addedMappings = 0;

        foreach (var roleDef in SystemRoleCatalog.All)
        {
            if (!existingRoles.TryGetValue(roleDef.Name, out var role))
                continue;

            var permCodes = defaultMap.TryGetValue(roleDef.Name, out var mapped)
                ? mapped
                : roleDef.Category switch
                {
                    Domain.Enums.RoleCategory.HospitalOperations or
                    Domain.Enums.RoleCategory.ClinicalStaff or
                    Domain.Enums.RoleCategory.EmergencyAndInpatient or
                    Domain.Enums.RoleCategory.Diagnostics or
                    Domain.Enums.RoleCategory.Pharmacy or
                    Domain.Enums.RoleCategory.Finance or
                    Domain.Enums.RoleCategory.AdministrativeSupport => ["Dashboard.Staff.View"],
                    _ => Array.Empty<string>()
                };

            foreach (var code in permCodes)
            {
                if (!existingPermissions.TryGetValue(code, out var permission))
                    continue;

                if (mappingSet.Add((role.Id, permission.Id)))
                {
                    dbContext.RolePermissions.Add(new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = permission.Id,
                        AssignedAtUtc = DateTime.UtcNow,
                        AssignedBy = "system-seeder"
                    });
                    addedMappings++;
                }
            }
        }

        if (addedMappings > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} default role-permission mappings.", addedMappings);
        }
    }

    private static Dictionary<string, string[]> BuildDefaultRolePermissionMap()
    {
        // Note: Super Administrator intentionally receives ZERO clinical patient record permissions
        // (Patients.*, ClinicalRecords.*, Prescriptions.*, Laboratory.*, Radiology.*, Pharmacy.*, Billing.*)
        return new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Super Administrator"] =
            [
                "Platform.Dashboard.View", "Platform.Hospital.View", "Platform.Hospital.Create", "Platform.Hospital.Edit",
                "Platform.Hospital.Manage", "Platform.Settings.View", "Platform.Settings.Configure",
                "Platform.FeatureFlags.Manage", "Platform.SupportAccess.Request",
                "Hospitals.Hospital.View", "Hospitals.Hospital.Create", "Hospitals.Hospital.Edit", "Hospitals.Hospital.Manage",
                "Branches.Branch.View", "Branches.Branch.Create", "Branches.Branch.Edit", "Branches.Branch.Manage",
                "Departments.Department.View", "Departments.Department.Create", "Departments.Department.Edit", "Departments.Department.Manage",
                "Doctors.Doctor.View", "Doctors.Doctor.Create", "Doctors.Doctor.Edit", "Doctors.Doctor.Manage",
                "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "Staff.Staff.Manage",
                "MasterData.MasterData.View", "MasterData.MasterData.Manage",
                "Users.User.View", "Users.User.Create", "Users.User.Edit", "Users.User.Deactivate",
                "Users.User.AssignRole", "Users.User.AssignPermission", "Users.User.AssignScope", "Users.User.ResetPassword",
                "Roles.Role.View", "Roles.Role.Create", "Roles.Role.Edit", "Roles.Role.Delete", "Roles.Role.Assign",
                "Roles.SystemRole.Manage", "Permissions.Permission.View", "Permissions.Permission.Manage",
                "AuditLogs.AuditLog.View", "AuditLogs.AuditLog.Export", "AuditLogs.AuthLog.View",
                "Settings.System.View", "Settings.System.Configure", "Settings.Hospital.View",
                "Wards.Ward.View", "Beds.Bed.View",
                "Reports.Administrative.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["System Administrator"] =
            [
                "Platform.Dashboard.View", "Platform.Hospital.View", "Platform.Settings.View", "Platform.Settings.Configure",
                "Platform.FeatureFlags.Manage", "Users.User.View", "Roles.Role.View", "Permissions.Permission.View",
                "AuditLogs.AuditLog.View", "AuditLogs.AuthLog.View", "Settings.System.View", "Settings.System.Configure"
            ],
            ["Security Administrator"] =
            [
                "Platform.Dashboard.View", "Users.User.View", "Users.User.Deactivate", "Users.User.ResetPassword",
                "Roles.Role.View", "Permissions.Permission.View", "AuditLogs.AuditLog.View", "AuditLogs.AuditLog.Export",
                "AuditLogs.AuthLog.View", "Reports.Administrative.View"
            ],
            ["Audit Officer"] =
            [
                "Platform.Dashboard.View", "Users.User.View", "Roles.Role.View", "Permissions.Permission.View",
                "AuditLogs.AuditLog.View", "AuditLogs.AuditLog.Export", "AuditLogs.AuthLog.View",
                "Reports.Administrative.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["IT Administrator"] =
            [
                "Platform.Dashboard.View", "Platform.Settings.View", "Settings.System.View", "AuditLogs.AuthLog.View"
            ],
            ["Hospital Administrator"] =
            [
                "Dashboard.HospitalAdmin.View",
                "Hospitals.Hospital.View", "Hospitals.Hospital.Edit",
                "Branches.Branch.View", "Branches.Branch.Create", "Branches.Branch.Edit", "Branches.Branch.Manage",
                "Departments.Department.View", "Departments.Department.Create", "Departments.Department.Edit", "Departments.Department.Manage",
                "Doctors.Doctor.View", "Doctors.Doctor.Create", "Doctors.Doctor.Edit", "Doctors.Doctor.Manage",
                "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "Staff.Staff.Manage",
                "MasterData.MasterData.View", "MasterData.MasterData.Manage",
                "Users.User.View", "Users.User.Create", "Users.User.Edit", "Users.User.Deactivate",
                "Users.User.AssignRole", "Users.User.AssignPermission", "Users.User.AssignScope", "Users.User.ResetPassword",
                "Roles.Role.View", "Roles.Role.Create", "Roles.Role.Edit", "Roles.Role.Delete", "Roles.Role.Assign",
                "Permissions.Permission.View", "Permissions.Permission.Manage",
                "AuditLogs.AuditLog.View", "AuditLogs.AuthLog.View",
                "Settings.Hospital.View", "Settings.Hospital.Configure",
                "Patients.Patient.View",
                "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Approve", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View", "OPD.Queue.Manage",
                "Wards.Ward.View", "Wards.Ward.Manage", "Beds.Bed.View", "Beds.Bed.Manage", "Beds.Bed.Allocate",
                "IPD.Admission.View", "IPD.Admission.Approve", "Emergency.Case.View",
                "Laboratory.TestMaster.View", "Laboratory.TestMaster.Manage",
                "Radiology.Service.View", "Radiology.Service.Manage",
                "Pharmacy.Medicine.View", "Pharmacy.Medicine.Create", "Pharmacy.Medicine.Edit", "Pharmacy.Stock.Manage",
                "Billing.Invoice.View", "Billing.Invoice.Create", "Billing.Invoice.Edit", "Billing.Invoice.Approve", "Billing.Payment.Create", "Billing.Discount.Approve", "Billing.Refund.Approve", "Billing.Tax.Manage",
                "Insurance.Provider.Manage", "Insurance.Claim.View",
                "Accounts.Account.View", "Accounts.Account.Manage", "Accounts.Journal.View",
                "OT.Schedule.View", "OT.Schedule.Manage", "BloodBank.Inventory.View",
                "Ambulance.Vehicle.View", "Facility.Maintenance.View", "Facility.Maintenance.Manage",
                "Telemedicine.Session.View", "Telemedicine.Session.Manage",
                "HR.Employee.View", "HR.Employee.Create", "HR.Employee.Edit", "HR.Leave.Approve", "HR.Payroll.Manage",
                "Inventory.Item.View", "Inventory.Item.Create", "Inventory.Item.Edit", "Inventory.Supplier.Manage", "Inventory.Requisition.Approve", "Inventory.PurchaseOrder.Approve", "Inventory.Stock.Adjust",
                "Reports.Operational.View", "Reports.Financial.View", "Reports.Administrative.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["Branch Administrator"] =
            [
                "Dashboard.HospitalAdmin.View",
                "Hospitals.Hospital.View", "Branches.Branch.View", "Branches.Branch.Edit",
                "Departments.Department.View", "Departments.Department.Create", "Departments.Department.Edit", "Departments.Department.Manage",
                "Doctors.Doctor.View", "Doctors.Doctor.Create", "Doctors.Doctor.Edit", "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit",
                "MasterData.MasterData.View",
                "Users.User.View", "Users.User.Create", "Users.User.Edit", "Users.User.Deactivate", "Users.User.AssignRole", "Users.User.AssignScope",
                "Roles.Role.View", "Permissions.Permission.View",
                "AuditLogs.AuditLog.View", "Settings.Hospital.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View", "OPD.Queue.Manage",
                "Wards.Ward.View", "Wards.Ward.Manage", "Beds.Bed.View", "Beds.Bed.Manage", "Beds.Bed.Allocate",
                "IPD.Admission.View", "IPD.Admission.Approve", "Emergency.Case.View",
                "Laboratory.TestMaster.View", "Radiology.Service.View",
                "Pharmacy.Medicine.View", "Inventory.Item.View", "Inventory.Requisition.Approve",
                "Billing.Invoice.View",
                "Reports.Operational.View", "Reports.Administrative.View"
            ],
            ["Receptionist"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Patients.Patient.Create", "Patients.Patient.Edit", "Patients.Patient.Print",
                "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View", "OPD.Queue.Manage",
                "Wards.Ward.View", "Beds.Bed.View", "IPD.Admission.View", "IPD.Admission.Create",
                "Emergency.Case.View", "Emergency.Case.Register",
                "Billing.Invoice.View", "Billing.Payment.Create", "Billing.Invoice.Print"
            ],
            ["Front Desk Executive"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Patients.Patient.Create", "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View"
            ],
            ["Patient Registration Officer"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Patients.Patient.Create", "Patients.Patient.Edit", "Patients.Patient.Manage", "Patients.Patient.Print",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create"
            ],
            ["Appointment Coordinator"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Create",
                "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Approve", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.Queue.View"
            ],
            ["Medical Records Officer"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Patients.Patient.Edit", "Patients.Patient.Manage", "Patients.Patient.Export", "Patients.Patient.Print",
                "AuditLogs.AuditLog.View"
            ],
            ["Doctor"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign", "ClinicalRecords.Record.Amend",
                "ClinicalRecords.Allergy.View", "ClinicalRecords.Allergy.Manage",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Prescriptions.Prescription.Approve",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Allocate",
                "IPD.Admission.View", "IPD.Admission.Create", "IPD.Admission.Approve", "IPD.Admission.Transfer", "IPD.Admission.Discharge", "IPD.DischargeClearance.Doctor",
                "Nursing.Care.View", "Emergency.Case.View", "Emergency.Case.Register", "Emergency.Triage.Record", "Emergency.Treatment.Manage", "Emergency.Case.Close",
                "Laboratory.TestMaster.View", "Laboratory.Order.View", "Laboratory.Order.Create", "Laboratory.CriticalAlert.Acknowledge", "Laboratory.Report.Print",
                "Radiology.Service.View", "Radiology.Order.View", "Radiology.Order.Create",
                "Pharmacy.Medicine.View", "Inventory.Item.View",
                "OT.Schedule.View", "Telemedicine.Session.View", "Telemedicine.Session.Manage",
                "Reports.Clinical.View"
            ],
            ["Senior Doctor"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Confirm", "Appointments.Appointment.Reschedule",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign", "ClinicalRecords.Record.Amend",
                "ClinicalRecords.Allergy.View", "ClinicalRecords.Allergy.Manage", "ClinicalRecords.EmergencyAccess.Use",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Prescriptions.Prescription.Approve",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Allocate",
                "IPD.Admission.View", "IPD.Admission.Create", "IPD.Admission.Approve", "IPD.Admission.Transfer", "IPD.Admission.Discharge", "IPD.DischargeClearance.Doctor",
                "Nursing.Care.View", "Emergency.Case.View", "Emergency.Case.Register", "Emergency.Triage.Record", "Emergency.Treatment.Manage", "Emergency.Case.Close",
                "Laboratory.TestMaster.View", "Laboratory.Order.View", "Laboratory.Order.Create", "Laboratory.CriticalAlert.Acknowledge", "Laboratory.Report.Print",
                "Radiology.Service.View", "Radiology.Order.View", "Radiology.Order.Create",
                "OT.Schedule.View", "Telemedicine.Session.View", "Telemedicine.Session.Manage",
                "Reports.Clinical.View"
            ],
            ["Consultant"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign", "ClinicalRecords.Record.Amend",
                "ClinicalRecords.Allergy.View", "ClinicalRecords.Allergy.Manage",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Prescriptions.Prescription.Approve",
                "Wards.Ward.View", "Beds.Bed.View", "IPD.Admission.View", "IPD.Admission.Create", "IPD.Admission.Approve", "IPD.Admission.Discharge", "IPD.DischargeClearance.Doctor",
                "Nursing.Care.View", "Emergency.Case.View", "Emergency.Treatment.Manage",
                "Laboratory.TestMaster.View", "Laboratory.Order.View", "Laboratory.Order.Create", "Laboratory.CriticalAlert.Acknowledge", "Laboratory.Report.Print",
                "Radiology.Service.View", "Radiology.Order.View", "Radiology.Order.Create",
                "OT.Schedule.View", "OT.Schedule.Manage", "OT.Record.Manage",
                "Telemedicine.Session.View", "Telemedicine.Session.Manage"
            ],
            ["Surgeon"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign", "ClinicalRecords.Record.Amend",
                "ClinicalRecords.Allergy.View", "ClinicalRecords.Allergy.Manage",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Prescriptions.Prescription.Approve",
                "Wards.Ward.View", "Beds.Bed.View", "IPD.Admission.View", "IPD.Admission.Create", "IPD.Admission.Approve", "IPD.DischargeClearance.Doctor",
                "Nursing.Care.View", "Emergency.Case.View", "Emergency.Treatment.Manage",
                "Laboratory.TestMaster.View", "Laboratory.Order.View", "Laboratory.Order.Create", "Laboratory.CriticalAlert.Acknowledge", "Laboratory.Report.Print",
                "Radiology.Service.View", "Radiology.Order.View", "Radiology.Order.Create",
                "OT.Schedule.View", "OT.Schedule.Manage", "OT.Record.Manage",
                "Telemedicine.Session.View", "Telemedicine.Session.Manage"
            ],
            ["Visiting Consultant"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete"
            ],
            ["Specialist"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete"
            ],
            ["Resident Doctor"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete"
            ],
            ["Medical Superintendent"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "OPD.OPDRegistration.View", "OPD.Queue.View",
                "OPD.Consultation.View", "Reports.Operational.View", "Reports.Clinical.View"
            ],
            ["Nurse"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage", "OPD.Consultation.View",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Manage", "IPD.Admission.View", "IPD.DischargeClearance.Nursing",
                "Nursing.Care.View", "Nursing.Care.Record", "Nursing.MAR.Administer",
                "Emergency.Case.View", "Emergency.Triage.Record",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Allergy.View",
                "Prescriptions.Prescription.View", "Laboratory.TestMaster.View", "Laboratory.Order.View", "Laboratory.Sample.Collect", "Radiology.Order.View"
            ],
            ["Head Nurse"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage", "OPD.Consultation.View",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Manage", "Beds.Bed.Allocate",
                "IPD.Admission.View", "IPD.Admission.Transfer", "IPD.DischargeClearance.Nursing",
                "Nursing.Care.View", "Nursing.Care.Record", "Nursing.MAR.Administer", "Nursing.Assignment.Manage",
                "Emergency.Case.View", "Emergency.Triage.Record",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Allergy.View",
                "Prescriptions.Prescription.View", "Laboratory.Order.View", "Reports.Clinical.View"
            ],
            ["Nursing Supervisor"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Patients.Patient.View",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Manage", "Beds.Bed.Allocate",
                "IPD.Admission.View", "IPD.Admission.Transfer", "IPD.DischargeClearance.Nursing",
                "Nursing.Care.View", "Nursing.Care.Record", "Nursing.MAR.Administer", "Nursing.Assignment.Manage",
                "ClinicalRecords.Record.View", "ClinicalRecords.Allergy.View", "Prescriptions.Prescription.View"
            ],
            ["Ward In-charge"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Patients.Patient.View",
                "Wards.Ward.View", "Wards.Ward.Manage", "Beds.Bed.View", "Beds.Bed.Manage", "Beds.Bed.Allocate",
                "IPD.Admission.View", "IPD.Admission.Transfer", "IPD.DischargeClearance.Nursing",
                "Nursing.Care.View", "Nursing.Care.Record", "Nursing.Assignment.Manage",
                "ClinicalRecords.Allergy.View"
            ],
            ["Emergency Department Staff"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View",
                "Patients.Patient.View", "Patients.Patient.Create",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Allocate", "IPD.Admission.View", "IPD.Admission.Create",
                "Nursing.Care.View", "Nursing.Care.Record", "Nursing.MAR.Administer",
                "ClinicalRecords.Record.View", "ClinicalRecords.Allergy.View",
                "Emergency.Case.View", "Emergency.Case.Register", "Emergency.Triage.Record", "Emergency.Treatment.Manage", "Emergency.Case.Close"
            ],
            ["ICU Staff"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Patients.Patient.View",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Manage", "IPD.Admission.View",
                "Nursing.Care.View", "Nursing.Care.Record", "Nursing.MAR.Administer",
                "ClinicalRecords.Record.View", "ClinicalRecords.Allergy.View", "Prescriptions.Prescription.View"
            ],
            ["Laboratory Technician"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Laboratory.TestMaster.View", "Laboratory.Order.View",
                "Laboratory.Sample.Collect", "Laboratory.Result.Process", "Laboratory.Report.Print"
            ],
            ["Laboratory Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Laboratory.TestMaster.View", "Laboratory.TestMaster.Manage", "Laboratory.Order.View", "Laboratory.Sample.Collect",
                "Laboratory.Result.Process", "Laboratory.Result.Verify", "Laboratory.Result.Approve", "Laboratory.CriticalAlert.Acknowledge", "Laboratory.Report.Print", "Reports.Clinical.View"
            ],
            ["Radiologist"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Radiology.Service.View", "Radiology.Order.View", "Radiology.Order.Schedule",
                "Radiology.Report.Create", "Radiology.Report.Verify", "Radiology.Report.Approve", "Reports.Clinical.View"
            ],
            ["Radiology Technician"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Radiology.Service.View", "Radiology.Order.View", "Radiology.Order.Schedule"
            ],
            ["Diagnostic Department Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "MasterData.MasterData.View",
                "Patients.Patient.View",
                "Laboratory.TestMaster.View", "Laboratory.TestMaster.Manage", "Laboratory.Order.View", "Laboratory.Sample.Collect",
                "Laboratory.Result.Process", "Laboratory.Result.Verify", "Laboratory.Result.Approve", "Laboratory.CriticalAlert.Acknowledge", "Laboratory.Report.Print",
                "Radiology.Service.View", "Radiology.Service.Manage", "Radiology.Order.View", "Radiology.Order.Schedule",
                "Radiology.Report.Create", "Radiology.Report.Verify", "Radiology.Report.Approve",
                "Reports.Clinical.View", "Reports.Operational.View"
            ],
            ["Pharmacist"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Prescriptions.Prescription.View", "Prescriptions.Prescription.Dispense",
                "ClinicalRecords.Allergy.View", "IPD.Admission.View", "IPD.DischargeClearance.Pharmacy",
                "Pharmacy.Medicine.View", "Pharmacy.Prescription.Dispense", "Pharmacy.Sale.Create"
            ],
            ["Senior Pharmacist"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Prescriptions.Prescription.View", "Prescriptions.Prescription.Approve", "Prescriptions.Prescription.Dispense",
                "ClinicalRecords.Allergy.View", "IPD.Admission.View", "IPD.DischargeClearance.Pharmacy",
                "Pharmacy.Medicine.View", "Pharmacy.Stock.Manage", "Pharmacy.Prescription.Dispense", "Pharmacy.Sale.Create", "Pharmacy.Return.Process"
            ],
            ["Pharmacy Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Prescriptions.Prescription.View", "Prescriptions.Prescription.Dispense",
                "ClinicalRecords.Allergy.View", "IPD.Admission.View", "IPD.DischargeClearance.Pharmacy",
                "Pharmacy.Medicine.View", "Pharmacy.Medicine.Create", "Pharmacy.Medicine.Edit", "Pharmacy.Stock.Manage",
                "Pharmacy.Prescription.Dispense", "Pharmacy.Sale.Create", "Pharmacy.Return.Process",
                "Inventory.Item.View", "Inventory.Supplier.Manage", "Reports.Operational.View"
            ],
            ["Pharmacy Inventory Officer"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "MasterData.MasterData.View",
                "Pharmacy.Medicine.View", "Pharmacy.Medicine.Create", "Pharmacy.Medicine.Edit", "Pharmacy.Stock.Manage",
                "Inventory.Item.View", "Inventory.Supplier.Manage"
            ],
            ["Billing Executive"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "IPD.Admission.View", "IPD.DischargeClearance.Billing",
                "Billing.Invoice.View", "Billing.Invoice.Create", "Billing.Invoice.Edit", "Billing.Invoice.Approve",
                "Billing.Invoice.Print", "Billing.Payment.Create", "Insurance.Claim.View"
            ],
            ["Cashier"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "IPD.Admission.View", "IPD.DischargeClearance.Billing",
                "Billing.Invoice.View", "Billing.Payment.Create", "Billing.Invoice.Print"
            ],
            ["Accountant"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View",
                "Billing.Invoice.View",
                "Accounts.Account.View", "Accounts.Account.Manage", "Accounts.Journal.View", "Accounts.Journal.Post",
                "Reports.Financial.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["Finance Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "MasterData.MasterData.View",
                "Billing.Invoice.View", "Billing.Invoice.Approve", "Billing.Invoice.Cancel",
                "Billing.Refund.Approve", "Billing.Discount.Approve", "Billing.Tax.Manage",
                "Insurance.Provider.Manage", "Insurance.Claim.View", "Insurance.Claim.Approve", "Insurance.Claim.Reject",
                "Accounts.Account.View", "Accounts.Account.Manage", "Accounts.Journal.View", "Accounts.Journal.Post",
                "Reports.Financial.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["Insurance Coordinator"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "IPD.Admission.View", "Billing.Invoice.View",
                "Insurance.Provider.Manage", "Insurance.Claim.View", "Insurance.Claim.Create"
            ],
            ["TPA Executive"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "IPD.Admission.View", "Billing.Invoice.View",
                "Insurance.Claim.View", "Insurance.Claim.Create"
            ],
            ["Claims Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "IPD.Admission.View", "Billing.Invoice.View",
                "Insurance.Provider.Manage", "Insurance.Claim.View", "Insurance.Claim.Create", "Insurance.Claim.Approve", "Insurance.Claim.Reject",
                "Reports.Financial.View"
            ],
            ["HR Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View",
                "Doctors.Doctor.View", "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "Staff.Staff.Manage",
                "MasterData.MasterData.View",
                "HR.Employee.View", "HR.Employee.Create", "HR.Employee.Edit",
                "HR.Leave.Approve", "HR.Payroll.Manage", "Reports.Administrative.View"
            ],
            ["HR Executive"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "MasterData.MasterData.View",
                "HR.Employee.View", "HR.Employee.Create", "HR.Employee.Edit"
            ],
            ["Procurement Officer"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "MasterData.MasterData.View",
                "Inventory.Item.View", "Inventory.Item.Create", "Inventory.Item.Edit", "Inventory.Supplier.Manage"
            ],
            ["Inventory Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "MasterData.MasterData.View",
                "Inventory.Item.View", "Inventory.Item.Create", "Inventory.Item.Edit",
                "Inventory.Supplier.Manage", "Inventory.Requisition.Approve", "Inventory.PurchaseOrder.Approve", "Inventory.Stock.Adjust",
                "Reports.Operational.View"
            ],
            ["Storekeeper"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "MasterData.MasterData.View",
                "Inventory.Item.View", "Inventory.Item.Create", "Inventory.Item.Edit", "Inventory.Stock.Adjust"
            ],
            ["OT Staff"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Patients.Patient.View",
                "IPD.Admission.View", "OT.Schedule.View", "OT.Schedule.Manage", "OT.Record.Manage"
            ],
            ["Blood Bank Officer"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "IPD.Admission.View",
                "BloodBank.Inventory.View", "BloodBank.Donor.Manage", "BloodBank.Bag.Issue"
            ],
            ["Payroll Officer"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Staff.Staff.View",
                "HR.Employee.View", "HR.Leave.Approve", "HR.Payroll.Manage", "Reports.Financial.View"
            ],
            ["Ambulance Coordinator"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View",
                "Patients.Patient.View", "Emergency.Case.View",
                "Ambulance.Vehicle.View", "Ambulance.Trip.Dispatch"
            ],
            ["Ambulance Driver"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View",
                "Ambulance.Vehicle.View", "Ambulance.Trip.Dispatch"
            ],
            ["Maintenance Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View",
                "Facility.Maintenance.View", "Facility.Maintenance.Manage", "Facility.Waste.Record"
            ],
            ["Housekeeping Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View",
                "Wards.Ward.View", "Beds.Bed.View", "Beds.Bed.Manage",
                "Facility.Maintenance.View", "Facility.Waste.Record"
            ],
            ["Patient"] =
            [
                "Dashboard.Patient.View", "Patients.Patient.ViewOwn", "Appointments.Appointment.ViewOwn",
                "Appointments.Appointment.Create", "Appointments.Appointment.Cancel",
                "ClinicalRecords.Record.ViewOwn", "Prescriptions.Prescription.ViewOwn", "Billing.Invoice.ViewOwn",
                "Telemedicine.Portal.Access"
            ],
            ["Patient Attendant"] =
            [
                "Dashboard.Patient.View", "Patients.Patient.ViewOwn", "Appointments.Appointment.ViewOwn"
            ],
            ["Insurance Reviewer"] =
            [
                "Insurance.Claim.View", "Billing.Invoice.View"
            ]
        };
    }
}
