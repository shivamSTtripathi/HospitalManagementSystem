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
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HMS.Infrastructure.Persistence.Seed;

/// <summary>
/// Strictly Development-only, idempotent operational sample data seeder covering all 66 role assignments
/// and Phases 1–9 workflows (Organization, Doctors/Staff, Patients, OPD, EMR/IPD/ER, LIS/Radiology,
/// Pharmacy/Inventory, Billing/Insurance/GL, and OT/Blood Bank/HR/Facility/Telemedicine).
/// Never runs in Staging or Production.
/// </summary>
public static class DevelopmentSampleDataSeeder
{
    public static async Task SeedAsync(
        HmsDbContext dbContext,
        IHostEnvironment environment,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                $"DevelopmentSampleDataSeeder refused to execute in environment '{environment.EnvironmentName}'. Sample operational data may only be seeded in Development.");
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await SeedCoreAsync(dbContext, logger, cancellationToken);
        });
    }

    private static async Task SeedCoreAsync(
        HmsDbContext dbContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc);

        // 1. Ensure baseline Hospital TEST01, second branch EAST, and full hospital departments exist.
        var (hospital, mainBranch, eastBranch, depts) = await EnsureOrganizationAsync(dbContext, cancellationToken);

        // 2. Ensure users for all 66 roles are active, scoped cleanly, and have a custom hospital role.
        var usersByName = await EnsureRoleScopesAndCustomRoleAsync(dbContext, hospital, mainBranch, eastBranch, depts, nowUtc, cancellationToken);

        // 3. Enable Telemedicine feature flag in dev if disabled so Telemedicine portal endpoints showcase live data.
        var teleFlag = await dbContext.FeatureFlags.FirstOrDefaultAsync(f => f.Code == "TELEMEDICINE", cancellationToken);
        if (teleFlag is not null && !teleFlag.IsEnabled)
        {
            teleFlag.SetEnabled(true);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 4. Phase 3: Doctors, Staff, Patients (+ link patient@hms.local)
        var doctors = await EnsureDoctorsAsync(dbContext, hospital.Id, mainBranch.Id, eastBranch.Id, depts, usersByName, cancellationToken);
        var staff = await EnsureStaffAsync(dbContext, hospital.Id, mainBranch.Id, eastBranch.Id, depts, usersByName, today, cancellationToken);
        var patients = await EnsurePatientsAsync(dbContext, hospital.Id, mainBranch.Id, eastBranch.Id, usersByName, nowUtc, cancellationToken);

        // 5. Phase 4: Doctor Availability, Appointments, OPD Registrations, Queues, Consultations
        var (appointments, consultations) = await EnsureOpdAndAppointmentsAsync(
            dbContext, hospital, mainBranch, depts, doctors, patients, nowUtc, today, cancellationToken);

        // 6. Phase 5: Allergies, EMR, Prescriptions, Wards/Rooms/Beds, Admissions, Nursing, Emergency
        var (prescriptions, admissions, emergencyCases) = await EnsureClinicalInpatientAndEmergencyAsync(
            dbContext, hospital.Id, mainBranch.Id, eastBranch.Id, depts, doctors, patients, consultations, usersByName, nowUtc, today, cancellationToken);

        // 7. Phase 6: LIS & Radiology
        var (labOrders, radOrders) = await EnsureDiagnosticsAsync(
            dbContext, hospital.Id, mainBranch.Id, depts, doctors, patients, consultations, admissions, usersByName, nowUtc, cancellationToken);

        // 8. Phase 7: Pharmacy & General Inventory/Procurement
        var (sales, _) = await EnsurePharmacyAndInventoryAsync(
            dbContext, hospital.Id, mainBranch.Id, eastBranch.Id, depts, patients, prescriptions, nowUtc, today, cancellationToken);

        // 9. Phase 8: Billing, Insurance & Balanced Double-Entry Accounts
        var invoices = await EnsureBillingInsuranceAndAccountsAsync(
            dbContext, hospital.Id, mainBranch.Id, patients, admissions, labOrders, radOrders, sales, nowUtc, today, cancellationToken);

        // 10. Phase 9: OT, Blood Bank, HR/Payroll, Ambulance, Maintenance/Waste, Telemedicine & Feedback
        await EnsurePhase9OperationsAsync(
            dbContext, hospital.Id, mainBranch.Id, eastBranch.Id, depts, doctors, staff, patients, admissions, appointments, invoices, nowUtc, today, cancellationToken);

        // 11. Realistic AuditLogs so SuperAdmin & HospitalAdmin dashboards look rich immediately.
        await EnsureAuditActivityAsync(dbContext, hospital.Id, mainBranch.Id, usersByName, nowUtc, cancellationToken);

        logger.LogInformation(
            "Development sample operational data verified/seeded for hospital {HospitalCode} ({HospitalName}).",
            hospital.Code, hospital.Name);
    }

    private static async Task<(Hospital Hospital, HospitalBranch MainBranch, HospitalBranch EastBranch, Dictionary<string, Department> Depts)>
        EnsureOrganizationAsync(HmsDbContext dbContext, CancellationToken ct)
    {
        var hospital = await dbContext.Hospitals.FirstOrDefaultAsync(h => h.Code == "TEST01", ct);
        if (hospital is null)
        {
            hospital = new Hospital
            {
                Name = "HMS Development Hospital",
                Code = "TEST01",
                RegistrationNumber = "MH-MUM-HMS-2026-001",
                LicenseNumber = "CLIN-EST-88412",
                HospitalType = "Multi-Specialty Hospital",
                AddressLine1 = "Plot 42, Health City Boulevard, Bandra East",
                City = "Mumbai",
                State = "Maharashtra",
                PinCode = "400051",
                Country = "India",
                ContactNumber = "+91-22-4090-1000",
                Email = "contact@hms.local",
                Website = "https://hms.local",
                TimeZoneId = "Asia/Kolkata",
                CurrencyCode = "INR",
                IsActive = true
            };
            dbContext.Hospitals.Add(hospital);
            await dbContext.SaveChangesAsync(ct);
        }
        else if (string.IsNullOrWhiteSpace(hospital.RegistrationNumber))
        {
            hospital.RegistrationNumber = "MH-MUM-HMS-2026-001";
            hospital.LicenseNumber = "CLIN-EST-88412";
            hospital.HospitalType = "Multi-Specialty Hospital";
            hospital.AddressLine1 = "Plot 42, Health City Boulevard, Bandra East";
            hospital.City = "Mumbai";
            hospital.State = "Maharashtra";
            hospital.PinCode = "400051";
            hospital.ContactNumber = "+91-22-4090-1000";
            hospital.Email = "contact@hms.local";
            hospital.Website = "https://hms.local";
            await dbContext.SaveChangesAsync(ct);
        }

        // Secondary hospital to showcase multi-hospital governance in SuperAdmin portal
        if (!await dbContext.Hospitals.AnyAsync(h => h.Code == "APEX02", ct))
        {
            var secondHospital = new Hospital
            {
                Name = "Apex Pune Specialty Medical Center",
                Code = "APEX02",
                RegistrationNumber = "MH-PUN-HMS-2026-002",
                LicenseNumber = "CLIN-EST-99210",
                HospitalType = "Super-Specialty Hospital",
                AddressLine1 = "18 Baner Medical Park",
                City = "Pune",
                State = "Maharashtra",
                PinCode = "411045",
                Country = "India",
                ContactNumber = "+91-20-6720-2000",
                Email = "pune@hms.local",
                Website = "https://pune.hms.local",
                TimeZoneId = "Asia/Kolkata",
                CurrencyCode = "INR",
                IsActive = true
            };
            dbContext.Hospitals.Add(secondHospital);
            await dbContext.SaveChangesAsync(ct);

            dbContext.HospitalBranches.Add(new HospitalBranch
            {
                HospitalId = secondHospital.Id,
                Name = "Baner Cardiac Campus",
                Code = "PUN-MAIN",
                AddressLine1 = "18 Baner Medical Park",
                City = "Pune",
                State = "Maharashtra",
                PinCode = "411045",
                ContactNumber = "+91-20-6720-2001",
                Email = "baner@hms.local",
                IsMainBranch = true,
                IsActive = true
            });
            await dbContext.SaveChangesAsync(ct);
        }

        var mainBranch = await dbContext.HospitalBranches
            .FirstOrDefaultAsync(b => b.HospitalId == hospital.Id && b.Code == "MAIN", ct);
        if (mainBranch is null)
        {
            mainBranch = new HospitalBranch
            {
                HospitalId = hospital.Id,
                Name = "Main Campus",
                Code = "MAIN",
                AddressLine1 = "Plot 42, Health City Boulevard, Bandra East",
                City = "Mumbai",
                State = "Maharashtra",
                PinCode = "400051",
                ContactNumber = "+91-22-4090-1001",
                Email = "main.campus@hms.local",
                IsMainBranch = true,
                IsActive = true
            };
            dbContext.HospitalBranches.Add(mainBranch);
            await dbContext.SaveChangesAsync(ct);
        }

        var eastBranch = await dbContext.HospitalBranches
            .FirstOrDefaultAsync(b => b.HospitalId == hospital.Id && b.Code == "EAST", ct);
        if (eastBranch is null)
        {
            eastBranch = new HospitalBranch
            {
                HospitalId = hospital.Id,
                Name = "East Wing Specialty & Diagnostics",
                Code = "EAST",
                AddressLine1 = "Tower B, Health City Annexe, Kurla",
                City = "Mumbai",
                State = "Maharashtra",
                PinCode = "400070",
                ContactNumber = "+91-22-4090-1050",
                Email = "eastwing@hms.local",
                IsMainBranch = false,
                IsActive = true
            };
            dbContext.HospitalBranches.Add(eastBranch);
            await dbContext.SaveChangesAsync(ct);
        }

        var deptSpecs = new (string Code, string Name, string Category, Guid BranchId, string Head)[]
        {
            ("GEN", "General Medicine", "Clinical", mainBranch.Id, "Dr. Ananya Nair"),
            ("CARD", "Cardiology", "Clinical", mainBranch.Id, "Dr. Vikram Mehta"),
            ("ORTHO", "Orthopedics", "Clinical", eastBranch.Id, "Dr. Meera Deshmukh"),
            ("SURG", "General Surgery", "Surgical", mainBranch.Id, "Dr. Rajeshwar Kulkarni"),
            ("EMERG", "Emergency & Trauma", "Emergency & Critical Care", mainBranch.Id, "Dr. Siddharth Verma"),
            ("ICU", "Intensive Care Unit", "Emergency & Critical Care", mainBranch.Id, "Dr. Siddharth Verma"),
            ("OT", "Operation Theatre", "Surgical", mainBranch.Id, "Dr. Rajeshwar Kulkarni"),
            ("LAB", "Central Pathology Laboratory", "Diagnostic", mainBranch.Id, "Dr. Shalini Rao"),
            ("RAD", "Radiology & Imaging", "Diagnostic", eastBranch.Id, "Dr. Kavita Iyer"),
            ("PHARM", "Central Pharmacy", "Pharmacy", mainBranch.Id, "Rohan Kulkarni"),
            ("BLOOD", "Blood Bank & Transfusion", "Diagnostic", mainBranch.Id, "Dr. Shalini Rao"),
            ("ACC", "Billing & Accounts", "Administrative", mainBranch.Id, "Priya Menon"),
            ("HR", "Human Resources & Payroll", "Administrative", mainBranch.Id, "Suresh Iyer"),
            ("INV", "Central Stores & Procurement", "Support", eastBranch.Id, "Manoj Patil")
        };

        var existingDepts = await dbContext.Departments
            .Where(d => d.HospitalId == hospital.Id)
            .ToListAsync(ct);

        var deptMap = existingDepts.ToDictionary(d => d.Code, StringComparer.OrdinalIgnoreCase);
        var addedDepts = false;

        foreach (var spec in deptSpecs)
        {
            if (!deptMap.TryGetValue(spec.Code, out var dept))
            {
                dept = new Department
                {
                    HospitalId = hospital.Id,
                    BranchId = spec.BranchId,
                    Code = spec.Code,
                    Name = spec.Name,
                    Category = spec.Category,
                    DepartmentHeadName = spec.Head,
                    ContactNumber = "+91-22-4090-1100",
                    Email = $"{spec.Code.ToLowerInvariant()}@hms.local",
                    IsActive = true
                };
                dbContext.Departments.Add(dept);
                deptMap[spec.Code] = dept;
                addedDepts = true;
            }
            else if (string.IsNullOrWhiteSpace(dept.DepartmentHeadName))
            {
                dept.DepartmentHeadName = spec.Head;
                dept.Email = $"{spec.Code.ToLowerInvariant()}@hms.local";
                addedDepts = true;
            }
        }

        if (addedDepts)
            await dbContext.SaveChangesAsync(ct);

        return (hospital, mainBranch, eastBranch, deptMap);
    }

    private static async Task<Dictionary<string, AppUser>> EnsureRoleScopesAndCustomRoleAsync(
        HmsDbContext dbContext,
        Hospital hospital,
        HospitalBranch mainBranch,
        HospitalBranch eastBranch,
        Dictionary<string, Department> depts,
        DateTime nowUtc,
        CancellationToken ct)
    {
        // Add one sample custom hospital role so SuperAdmin/HospitalAdmin custom role metrics are non-zero.
        const string customRoleName = "Clinical Quality Coordinator";
        if (!await dbContext.Roles.AnyAsync(r => r.Name == customRoleName, ct))
        {
            var customRole = new AppRole
            {
                Name = customRoleName,
                NormalizedName = customRoleName.ToUpperInvariant(),
                Description = "Hospital custom quality & accreditation coordinator role",
                Category = RoleCategory.HospitalOperations,
                IsSystemRole = false,
                IsPlatformRole = false,
                HospitalId = hospital.Id
            };
            dbContext.Roles.Add(customRole);
            await dbContext.SaveChangesAsync(ct);

            var viewPermCodes = new[]
            {
                "Dashboard.Staff.View",
                "Patients.Patient.View",
                "ClinicalRecords.Record.View",
                "AuditLogs.AuditLog.View"
            };
            var perms = await dbContext.Permissions
                .Where(p => viewPermCodes.Contains(p.Code))
                .ToListAsync(ct);
            foreach (var p in perms)
            {
                dbContext.RolePermissions.Add(new RolePermission
                {
                    RoleId = customRole.Id,
                    PermissionId = p.Id,
                    AssignedBy = "dev-sample-seeder"
                });
            }
            await dbContext.SaveChangesAsync(ct);
        }

        var users = await dbContext.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.HospitalAssignments)
            .Include(u => u.BranchAssignments)
            .Include(u => u.DepartmentAssignments)
            .ToListAsync(ct);

        var usersByName = new Dictionary<string, AppUser>(StringComparer.OrdinalIgnoreCase);
        var scopeAdded = false;

        foreach (var u in users)
        {
            if (!string.IsNullOrWhiteSpace(u.UserName))
                usersByName[u.UserName] = u;

            if (u.UserCategory == UserPortalType.SuperAdmin || u.UserCategory == UserPortalType.Patient)
                continue;

            // Ensure every HospitalAdmin / Staff user has at least main hospital & branch scope
            if (!u.HospitalAssignments.Any(h => h.HospitalId == hospital.Id))
            {
                dbContext.UserHospitalAssignments.Add(new UserHospitalAssignment
                {
                    UserId = u.Id,
                    HospitalId = hospital.Id,
                    HospitalCode = hospital.Code,
                    HospitalName = hospital.Name,
                    IsPrimary = true,
                    IsActive = true,
                    AssignedAtUtc = nowUtc,
                    AssignedBy = "dev-sample-seeder"
                });
                scopeAdded = true;
            }

            if (u.BranchAssignments.Count == 0)
            {
                var roleName = u.UserRoles.FirstOrDefault()?.Role.Name ?? string.Empty;
                var targetBranch = roleName.Contains("Radiolog", StringComparison.OrdinalIgnoreCase)
                                   || roleName.Contains("Store", StringComparison.OrdinalIgnoreCase)
                    ? eastBranch
                    : mainBranch;

                dbContext.UserBranchAssignments.Add(new UserBranchAssignment
                {
                    UserId = u.Id,
                    HospitalId = hospital.Id,
                    BranchId = targetBranch.Id,
                    BranchCode = targetBranch.Code,
                    BranchName = targetBranch.Name,
                    IsPrimary = true,
                    IsActive = true,
                    AssignedAtUtc = nowUtc,
                    AssignedBy = "dev-sample-seeder"
                });
                scopeAdded = true;
            }

            if (u.DepartmentAssignments.Count == 0 && u.UserCategory == UserPortalType.Staff)
            {
                var targetDept = MapUserToDepartment(u.UserName ?? string.Empty, depts);
                if (targetDept is not null)
                {
                    dbContext.UserDepartmentAssignments.Add(new UserDepartmentAssignment
                    {
                        UserId = u.Id,
                        HospitalId = hospital.Id,
                        BranchId = targetDept.BranchId ?? mainBranch.Id,
                        DepartmentId = targetDept.Id,
                        DepartmentCode = targetDept.Code,
                        DepartmentName = targetDept.Name,
                        IsPrimary = true,
                        IsActive = true,
                        AssignedAtUtc = nowUtc,
                        AssignedBy = "dev-sample-seeder"
                    });
                    scopeAdded = true;
                }
            }
        }

        if (scopeAdded)
            await dbContext.SaveChangesAsync(ct);

        return usersByName;
    }

    private static Department? MapUserToDepartment(string userName, Dictionary<string, Department> depts)
    {
        var key = userName.ToLowerInvariant() switch
        {
            "senior_doctor" or "consultant" => "CARD",
            "surgeon" => "SURG",
            "specialist" or "emergency_department_staff" or "ambulance_coordinator" or "ambulance_driver" => "EMERG",
            "icu_staff" => "ICU",
            "ot_staff" => "OT",
            "laboratory_technician" or "laboratory_manager" or "diagnostic_department_manager" => "LAB",
            "blood_bank_officer" => "BLOOD",
            "radiologist" or "radiology_technician" => "RAD",
            "pharmacist" or "senior_pharmacist" or "pharmacy_manager" or "pharmacy_inventory_officer" => "PHARM",
            "billing_executive" or "cashier" or "accountant" or "finance_manager" or "insurance_coordinator" or "tpa_executive" or "claims_manager" or "insurance_reviewer" => "ACC",
            "hr_manager" or "hr_executive" or "payroll_officer" => "HR",
            "inventory_manager" or "storekeeper" or "procurement_officer" or "maintenance_manager" or "housekeeping_manager" => "INV",
            _ => "GEN"
        };

        return depts.TryGetValue(key, out var d) ? d : depts.Values.FirstOrDefault();
    }

    private static async Task<Dictionary<string, Doctor>> EnsureDoctorsAsync(
        HmsDbContext dbContext,
        Guid hospitalId,
        Guid mainBranchId,
        Guid eastBranchId,
        Dictionary<string, Department> depts,
        Dictionary<string, AppUser> usersByName,
        CancellationToken ct)
    {
        var specs = new (string Code, string UserName, string FullName, string Gender, DateOnly Dob, string Phone, string Email, string RegNo, string Qual, string Spec, int Exp, decimal Fee, string DeptCode, Guid BranchId)[]
        {
            ("DOC-1001", "senior_doctor", "Vikram Mehta", "Male", new DateOnly(1979, 5, 14), "+91-98201-11001", "vikram.mehta@hms.local", "MMC-2004-41890", "MD, DM (Cardiology)", "Cardiology", 19, 1200m, "CARD", mainBranchId),
            ("DOC-1002", "doctor", "Ananya Nair", "Female", new DateOnly(1986, 9, 22), "+91-98201-11002", "ananya.nair@hms.local", "MMC-2011-62415", "MBBS, MD (Internal Medicine)", "General Medicine", 12, 750m, "GEN", mainBranchId),
            ("DOC-1003", "surgeon", "Rajeshwar Kulkarni", "Male", new DateOnly(1981, 3, 8), "+91-98201-11003", "r.kulkarni@hms.local", "MMC-2006-51022", "MS (General Surgery), FMAS", "General Surgery", 16, 1500m, "SURG", mainBranchId),
            ("DOC-1004", "consultant", "Meera Deshmukh", "Female", new DateOnly(1984, 11, 30), "+91-98201-11004", "meera.deshmukh@hms.local", "MMC-2009-58741", "MS (Orthopedics)", "Orthopedics", 14, 1000m, "ORTHO", eastBranchId),
            ("DOC-1005", "specialist", "Siddharth Verma", "Male", new DateOnly(1988, 7, 19), "+91-98201-11005", "siddharth.verma@hms.local", "MMC-2013-70233", "MD (Emergency Medicine)", "Emergency Medicine", 10, 900m, "EMERG", mainBranchId),
            ("DOC-1006", "radiologist", "Kavita Iyer", "Female", new DateOnly(1985, 1, 25), "+91-98201-11006", "kavita.iyer@hms.local", "MMC-2010-60319", "MD (Radiodiagnosis)", "Radiology", 13, 850m, "RAD", eastBranchId)
        };

        var existing = await dbContext.Doctors
            .Where(d => d.HospitalId == hospitalId)
            .ToDictionaryAsync(d => d.DoctorCode, StringComparer.OrdinalIgnoreCase, ct);

        var added = false;
        foreach (var s in specs)
        {
            if (existing.ContainsKey(s.Code))
                continue;

            usersByName.TryGetValue(s.UserName, out var linkedUser);
            var doc = new Doctor
            {
                HospitalId = hospitalId,
                PrimaryBranchId = s.BranchId,
                UserId = linkedUser?.Id,
                DoctorCode = s.Code,
                EmployeeCode = $"EMP-{s.Code}",
                FullName = s.FullName,
                Gender = s.Gender,
                DateOfBirth = s.Dob,
                ContactNumber = s.Phone,
                Email = s.Email,
                MedicalRegistrationNumber = s.RegNo,
                Qualification = s.Qual,
                Specialization = s.Spec,
                ExperienceYears = s.Exp,
                ConsultationFee = s.Fee,
                DefaultSlotDurationMinutes = 15,
                Bio = $"Senior specialist in {s.Spec} at HMS Development Hospital.",
                EmploymentStatus = StaffEmploymentStatus.Active,
                IsActive = true
            };

            if (depts.TryGetValue(s.DeptCode, out var dept))
            {
                doc.DoctorDepartments.Add(new DoctorDepartment
                {
                    DepartmentId = dept.Id,
                    BranchId = s.BranchId,
                    IsPrimary = true,
                    AssignedBy = "dev-sample-seeder"
                });
            }

            dbContext.Doctors.Add(doc);
            existing[s.Code] = doc;
            added = true;
        }

        if (added)
            await dbContext.SaveChangesAsync(ct);

        return existing;
    }

    private static async Task<Dictionary<string, StaffMember>> EnsureStaffAsync(
        HmsDbContext dbContext,
        Guid hospitalId,
        Guid mainBranchId,
        Guid eastBranchId,
        Dictionary<string, Department> depts,
        Dictionary<string, AppUser> usersByName,
        DateOnly today,
        CancellationToken ct)
    {
        var specs = new (string Code, string UserName, string FullName, string Phone, string Email, string Designation, string Category, string DeptCode, Guid BranchId)[]
        {
            ("STF-1001", "nurse", "Lakshmi Nair", "+91-98202-22001", "lakshmi.nair@hms.local", "Staff Nurse", "Nurse", "GEN", mainBranchId),
            ("STF-1002", "head_nurse", "Sunita Fernandes", "+91-98202-22002", "sunita.fernandes@hms.local", "Nursing Superintendent", "Nurse", "ICU", mainBranchId),
            ("STF-1003", "pharmacist", "Rohan Kulkarni", "+91-98202-22003", "rohan.kulkarni@hms.local", "Chief Pharmacist", "Pharmacist", "PHARM", mainBranchId),
            ("STF-1004", "laboratory_technician", "Deepak Joshi", "+91-98202-22004", "deepak.joshi@hms.local", "Senior Lab Technologist", "Laboratory Technician", "LAB", mainBranchId),
            ("STF-1005", "laboratory_manager", "Dr. Shalini Rao", "+91-98202-22005", "shalini.rao@hms.local", "Laboratory Manager", "Laboratory Technician", "LAB", mainBranchId),
            ("STF-1006", "radiology_technician", "Arjun Menon", "+91-98202-22006", "arjun.menon@hms.local", "Radiographer", "Radiology Technician", "RAD", eastBranchId),
            ("STF-1007", "hr_manager", "Suresh Iyer", "+91-98202-22007", "suresh.iyer@hms.local", "HR Manager", "HR Personnel", "HR", mainBranchId),
            ("STF-1008", "payroll_officer", "Nandini Rao", "+91-98202-22008", "nandini.rao@hms.local", "Payroll Officer", "HR Personnel", "HR", mainBranchId),
            ("STF-1009", "accountant", "Priya Menon", "+91-98202-22009", "priya.menon@hms.local", "Accounts Officer", "Accountant", "ACC", mainBranchId),
            ("STF-1010", "ambulance_driver", "Ramesh Yadav", "+91-98202-22010", "ramesh.yadav@hms.local", "Emergency Fleet Driver", "Support", "EMERG", mainBranchId)
        };

        var existing = await dbContext.StaffMembers
            .Where(s => s.HospitalId == hospitalId)
            .ToDictionaryAsync(s => s.StaffCode, StringComparer.OrdinalIgnoreCase, ct);

        var added = false;
        foreach (var s in specs)
        {
            if (existing.ContainsKey(s.Code))
                continue;

            usersByName.TryGetValue(s.UserName, out var linkedUser);
            depts.TryGetValue(s.DeptCode, out var dept);

            var member = new StaffMember
            {
                HospitalId = hospitalId,
                BranchId = s.BranchId,
                DepartmentId = dept?.Id,
                UserId = linkedUser?.Id,
                StaffCode = s.Code,
                EmployeeCode = $"EMP-{s.Code}",
                FullName = s.FullName,
                ContactNumber = s.Phone,
                Email = s.Email,
                Designation = s.Designation,
                StaffCategory = s.Category,
                JoiningDate = today.AddYears(-2),
                EmploymentStatus = StaffEmploymentStatus.Active,
                IsActive = true
            };
            dbContext.StaffMembers.Add(member);
            existing[s.Code] = member;
            added = true;
        }

        if (added)
            await dbContext.SaveChangesAsync(ct);

        return existing;
    }

    private static async Task<Dictionary<string, Patient>> EnsurePatientsAsync(
        HmsDbContext dbContext,
        Guid hospitalId,
        Guid mainBranchId,
        Guid eastBranchId,
        Dictionary<string, AppUser> usersByName,
        DateTime nowUtc,
        CancellationToken ct)
    {
        usersByName.TryGetValue("patient", out var patientPortalUser);

        var specs = new (string Mrn, string FullName, DateOnly Dob, int Age, string Gender, string Blood, string Phone, string Email, string PatientType, string City, string Pin, Guid BranchId, Guid? UserId)[]
        {
            ("MRN-1001", "Aarav Sharma", new DateOnly(1990, 4, 12), 36, "Male", "O+", "+91-98111-10001", "aarav.sharma@hms-patient.local", "Insurance", "Mumbai", "400051", mainBranchId, patientPortalUser?.Id),
            ("MRN-1002", "Priya Nair", new DateOnly(1987, 8, 25), 39, "Female", "A+", "+91-98111-10002", "priya.nair@hms-patient.local", "General", "Mumbai", "400050", mainBranchId, null),
            ("MRN-1003", "Rohan Verma", new DateOnly(1978, 1, 18), 48, "Male", "B+", "+91-98111-10003", "rohan.verma@hms-patient.local", "Corporate", "Navi Mumbai", "400703", eastBranchId, null),
            ("MRN-1004", "Sunita Devi", new DateOnly(1962, 11, 5), 64, "Female", "AB+", "+91-98111-10004", "sunita.devi@hms-patient.local", "Emergency", "Mumbai", "400070", mainBranchId, null),
            ("MRN-1005", "Karthik Reddy", new DateOnly(1993, 6, 14), 33, "Male", "O-", "+91-98111-10005", "karthik.reddy@hms-patient.local", "Insurance", "Thane", "400601", mainBranchId, null),
            ("MRN-1006", "Neha Kapoor", new DateOnly(1996, 12, 2), 30, "Female", "B-", "+91-98111-10006", "neha.kapoor@hms-patient.local", "General", "Mumbai", "400053", eastBranchId, null),
            ("MRN-1007", "Mohammed Tariq", new DateOnly(1974, 3, 29), 52, "Male", "A-", "+91-98111-10007", "m.tariq@hms-patient.local", "General", "Mumbai", "400011", mainBranchId, null),
            ("MRN-1008", "Aarav K. Sharma", new DateOnly(1990, 4, 12), 36, "Male", "O+", "+91-98111-10008", "aarav.k@hms-patient.local", "General", "Mumbai", "400051", mainBranchId, null)
        };

        var existing = await dbContext.Patients
            .Where(p => p.HospitalId == hospitalId)
            .ToDictionaryAsync(p => p.RegistrationNumber, StringComparer.OrdinalIgnoreCase, ct);

        var added = false;
        foreach (var s in specs)
        {
            if (existing.TryGetValue(s.Mrn, out var found))
            {
                if (s.UserId.HasValue && found.UserId is null)
                {
                    found.UserId = s.UserId;
                    added = true;
                }
                continue;
            }

            var patient = new Patient
            {
                HospitalId = hospitalId,
                RegisteredBranchId = s.BranchId,
                UserId = s.UserId,
                RegistrationNumber = s.Mrn,
                FullName = s.FullName,
                DateOfBirth = s.Dob,
                AgeYears = s.Age,
                Gender = s.Gender,
                BloodGroup = s.Blood,
                ContactNumber = s.Phone,
                Email = s.Email,
                PatientType = s.PatientType,
                RegistrationSource = "FrontDesk",
                RegisteredAtUtc = nowUtc.AddDays(-10),
                AdministrativeNotes = s.Mrn == "MRN-1001" ? "Primary self-service portal linked patient." : null,
                PrivacyConsentAccepted = true,
                ConsentCapturedAtUtc = nowUtc.AddDays(-10),
                IsActive = true
            };
            patient.Addresses.Add(new PatientAddress
            {
                AddressType = "Primary",
                AddressLine1 = $"Flat 302, Sunrise Residency, {s.City}",
                City = s.City,
                State = "Maharashtra",
                PinCode = s.Pin,
                Country = "India",
                IsPrimary = true
            });
            patient.Contacts.Add(new PatientContact
            {
                ContactPersonName = $"{s.FullName.Split(' ')[0]} Emergency Kin",
                Relationship = "Spouse / Family",
                ContactNumber = "+91-98999-" + s.Phone[^5..],
                IsEmergencyContact = true,
                IsPrimary = true
            });

            dbContext.Patients.Add(patient);
            existing[s.Mrn] = patient;
            added = true;
        }

        if (added)
            await dbContext.SaveChangesAsync(ct);

        // Seed one pending duplicate review alert for front-desk demo
        var p1 = existing["MRN-1001"];
        var p8 = existing["MRN-1008"];
        if (!await dbContext.PatientDuplicateReviews.AnyAsync(r => r.HospitalId == hospitalId && r.PrimaryPatientId == p1.Id && r.CandidatePatientId == p8.Id, ct))
        {
            dbContext.PatientDuplicateReviews.Add(new PatientDuplicateReview
            {
                HospitalId = hospitalId,
                PrimaryPatientId = p1.Id,
                CandidatePatientId = p8.Id,
                MatchReason = "Matching Date of Birth (1990-04-12) and similar name 'Aarav Sharma' / 'Aarav K. Sharma'.",
                Status = DuplicateReviewStatus.PendingReview
            });
            await dbContext.SaveChangesAsync(ct);
        }

        return existing;
    }

    private static async Task<(Dictionary<string, Appointment> Appointments, Dictionary<string, Consultation> Consultations)>
        EnsureOpdAndAppointmentsAsync(
            HmsDbContext dbContext,
            Hospital hospital,
            HospitalBranch mainBranch,
            Dictionary<string, Department> depts,
            Dictionary<string, Doctor> doctors,
            Dictionary<string, Patient> patients,
            DateTime nowUtc,
            DateOnly today,
            CancellationToken ct)
    {
        var hospitalId = hospital.Id;

        // Doctor weekly availability windows (Mon-Sat 09:00 - 17:00)
        if (!await dbContext.DoctorAvailabilities.AnyAsync(a => a.HospitalId == hospitalId, ct))
        {
            var clinicDays = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
            };
            foreach (var doc in doctors.Values)
            {
                var branchId = doc.PrimaryBranchId ?? mainBranch.Id;
                foreach (var day in clinicDays)
                {
                    dbContext.DoctorAvailabilities.Add(new DoctorAvailability
                    {
                        HospitalId = hospitalId,
                        BranchId = branchId,
                        DoctorId = doc.Id,
                        DayOfWeek = day,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(17, 0),
                        BreakStartTime = new TimeOnly(13, 0),
                        BreakEndTime = new TimeOnly(14, 0),
                        SlotDurationMinutes = 15,
                        IsActive = true
                    });
                }
            }

            dbContext.DoctorUnavailablePeriods.Add(new DoctorUnavailablePeriod
            {
                HospitalId = hospitalId,
                BranchId = mainBranch.Id,
                DoctorId = doctors["DOC-1001"].Id,
                StartDateTimeUtc = nowUtc.Date.AddDays(5).AddHours(9),
                EndDateTimeUtc = nowUtc.Date.AddDays(5).AddHours(17),
                PeriodType = DoctorUnavailablePeriodType.Leave,
                Reason = "National Cardiology Conference (CME)",
                IsActive = true
            });

            await dbContext.SaveChangesAsync(ct);
        }

        // Appointments across statuses
        var apptSpecs = new (string Num, string DocCode, string DeptCode, string PatMrn, DateOnly Date, TimeOnly Start, TimeOnly End, string Type, string ConsultType, string Source, AppointmentStatus Status, string Reason)[]
        {
            ("APT-1001", "DOC-1001", "CARD", "MRN-1001", today.AddDays(-2), new TimeOnly(10, 0), new TimeOnly(10, 15), "New Consultation", "In-Person", "Online", AppointmentStatus.Completed, "Chest tightness and lipid screening"),
            ("APT-1002", "DOC-1002", "GEN", "MRN-1002", today, new TimeOnly(9, 30), new TimeOnly(9, 45), "New Consultation", "In-Person", "Staff", AppointmentStatus.Completed, "Persistent fever and fatigue"),
            ("APT-1003", "DOC-1002", "GEN", "MRN-1003", today, new TimeOnly(10, 0), new TimeOnly(10, 15), "Follow-Up", "In-Person", "Staff", AppointmentStatus.InProgress, "Hypertension medication review"),
            ("APT-1004", "DOC-1002", "GEN", "MRN-1005", today, new TimeOnly(10, 30), new TimeOnly(10, 45), "New Consultation", "In-Person", "Online", AppointmentStatus.Arrived, "Annual health checkup"),
            ("APT-1005", "DOC-1001", "CARD", "MRN-1006", today, new TimeOnly(11, 0), new TimeOnly(11, 15), "New Consultation", "In-Person", "Staff", AppointmentStatus.Confirmed, "Palpitations evaluation"),
            ("APT-1006", "DOC-1004", "ORTHO", "MRN-1007", today.AddDays(1), new TimeOnly(11, 30), new TimeOnly(11, 45), "Follow-Up", "In-Person", "Staff", AppointmentStatus.Scheduled, "Right knee osteoarthritis review"),
            ("APT-1007", "DOC-1001", "CARD", "MRN-1001", today.AddDays(2), new TimeOnly(15, 0), new TimeOnly(15, 15), "Teleconsultation", "Video", "PatientPortal", AppointmentStatus.Confirmed, "Follow-up lipid and ECG report discussion"),
            ("APT-1008", "DOC-1003", "SURG", "MRN-1002", today.AddDays(-1), new TimeOnly(14, 0), new TimeOnly(14, 15), "New Consultation", "In-Person", "Staff", AppointmentStatus.Cancelled, "Rescheduled by patient request")
        };

        var existingAppts = await dbContext.Appointments
            .Where(a => a.HospitalId == hospitalId)
            .ToDictionaryAsync(a => a.AppointmentNumber, StringComparer.OrdinalIgnoreCase, ct);

        var addedAppts = false;
        foreach (var s in apptSpecs)
        {
            if (existingAppts.ContainsKey(s.Num))
                continue;

            var doc = doctors[s.DocCode];
            var pat = patients[s.PatMrn];
            var dept = depts[s.DeptCode];
            var startUtc = s.Date.ToDateTime(s.Start).AddHours(-5).AddMinutes(-30);
            var endUtc = s.Date.ToDateTime(s.End).AddHours(-5).AddMinutes(-30);

            var appt = new Appointment
            {
                HospitalId = hospitalId,
                BranchId = doc.PrimaryBranchId ?? mainBranch.Id,
                DepartmentId = dept.Id,
                DoctorId = doc.Id,
                PatientId = pat.Id,
                AppointmentNumber = s.Num,
                AppointmentDate = s.Date,
                StartTime = s.Start,
                EndTime = s.End,
                StartDateTimeUtc = startUtc,
                EndDateTimeUtc = endUtc,
                AppointmentType = s.Type,
                ConsultationType = s.ConsultType,
                BookingSource = s.Source,
                Status = s.Status,
                ReasonForVisit = s.Reason,
                CancellationReason = s.Status == AppointmentStatus.Cancelled ? "Patient requested next week slot." : null
            };
            appt.StatusHistories.Add(new AppointmentStatusHistory
            {
                FromStatus = null,
                ToStatus = s.Status,
                ChangedBy = "dev-sample-seeder",
                ChangedAtUtc = nowUtc.AddHours(-3),
                Remarks = $"Seeded appointment in {s.Status} state."
            });

            dbContext.Appointments.Add(appt);
            existingAppts[s.Num] = appt;
            addedAppts = true;
        }
        if (addedAppts)
            await dbContext.SaveChangesAsync(ct);

        // OPD Registrations + Queues + Consultations
        var regSpecs = new (string OpdNum, string ApptNum, string DocCode, string DeptCode, string PatMrn, DateOnly VisitDate, bool WalkIn, OpdRegistrationStatus RegStatus, QueueStatus QueueStatus, int Token, string Complaint)[]
        {
            ("OPD-1001", "APT-1001", "DOC-1001", "CARD", "MRN-1001", today.AddDays(-2), false, OpdRegistrationStatus.Completed, QueueStatus.Completed, 1, "Exertional chest discomfort for 3 days"),
            ("OPD-1002", "APT-1002", "DOC-1002", "GEN", "MRN-1002", today, false, OpdRegistrationStatus.Completed, QueueStatus.Completed, 1, "Low-grade fever and body ache since 4 days"),
            ("OPD-1003", "APT-1003", "DOC-1002", "GEN", "MRN-1003", today, false, OpdRegistrationStatus.InConsultation, QueueStatus.InConsultation, 2, "Routine BP review and medication refill"),
            ("OPD-1004", "APT-1004", "DOC-1002", "GEN", "MRN-1005", today, false, OpdRegistrationStatus.InQueue, QueueStatus.Called, 3, "Annual preventive executive checkup"),
            ("OPD-1005", string.Empty, "DOC-1002", "GEN", "MRN-1007", today, true, OpdRegistrationStatus.InQueue, QueueStatus.Waiting, 4, "Mild gastritis after meals")
        };

        var existingRegs = await dbContext.OpdRegistrations
            .Where(r => r.HospitalId == hospitalId)
            .ToDictionaryAsync(r => r.OpdNumber, StringComparer.OrdinalIgnoreCase, ct);

        var addedRegs = false;
        foreach (var r in regSpecs)
        {
            if (existingRegs.ContainsKey(r.OpdNum))
                continue;

            var doc = doctors[r.DocCode];
            var pat = patients[r.PatMrn];
            var dept = depts[r.DeptCode];
            var branchId = doc.PrimaryBranchId ?? mainBranch.Id;
            existingAppts.TryGetValue(r.ApptNum, out var linkedAppt);

            var reg = new OpdRegistration
            {
                HospitalId = hospitalId,
                BranchId = branchId,
                DepartmentId = dept.Id,
                DoctorId = doc.Id,
                PatientId = pat.Id,
                AppointmentId = linkedAppt?.Id,
                OpdNumber = r.OpdNum,
                VisitDate = r.VisitDate,
                RegistrationDateTimeUtc = nowUtc.AddHours(-2),
                IsWalkIn = r.WalkIn,
                Status = r.RegStatus,
                ChiefComplaint = r.Complaint,
                ConsultationFee = doc.ConsultationFee
            };

            var queue = new OpdQueue
            {
                HospitalId = hospitalId,
                BranchId = branchId,
                DepartmentId = dept.Id,
                DoctorId = doc.Id,
                PatientId = pat.Id,
                OpdRegistration = reg,
                QueueDate = r.VisitDate,
                TokenNumber = r.Token,
                Status = r.QueueStatus,
                QueuedAtUtc = nowUtc.AddHours(-2),
                CalledAtUtc = r.QueueStatus is QueueStatus.Called or QueueStatus.InConsultation or QueueStatus.Completed ? nowUtc.AddMinutes(-45) : null,
                ConsultationStartedAtUtc = r.QueueStatus is QueueStatus.InConsultation or QueueStatus.Completed ? nowUtc.AddMinutes(-30) : null,
                CompletedAtUtc = r.QueueStatus == QueueStatus.Completed ? nowUtc.AddMinutes(-15) : null,
                CurrentRemarks = r.QueueStatus == QueueStatus.Waiting ? "Waiting at Reception Desk 2" : "Active clinic queue"
            };
            queue.Histories.Add(new OpdQueueHistory
            {
                FromStatus = null,
                ToStatus = r.QueueStatus,
                ChangedBy = "receptionist",
                ChangedAtUtc = nowUtc.AddMinutes(-30),
                Remarks = "Token issued"
            });

            dbContext.OpdRegistrations.Add(reg);
            dbContext.OpdQueues.Add(queue);
            existingRegs[r.OpdNum] = reg;
            addedRegs = true;
        }

        if (addedRegs)
        {
            await dbContext.SaveChangesAsync(ct);

            // Sync daily OPD queue sequence numbers so subsequent live walk-ins don't collide on TokenNumber.
            var dateScope = today.ToString("yyyyMMdd");
            var docGen = doctors["DOC-1002"];
            var tokenScope = $"{(docGen.PrimaryBranchId ?? mainBranch.Id):N}_{docGen.Id:N}_{dateScope}".ToUpperInvariant();
            var seq = await dbContext.NumberSequences.FirstOrDefaultAsync(
                n => n.HospitalId == hospitalId && n.SequenceType == "OPD_QUEUE_TOKEN" && n.ScopeKey == tokenScope,
                ct);
            if (seq is null)
            {
                dbContext.NumberSequences.Add(new NumberSequence
                {
                    HospitalId = hospitalId,
                    SequenceType = "OPD_QUEUE_TOKEN",
                    ScopeKey = tokenScope,
                    Prefix = "OPD_QUEUE_TOKEN",
                    CurrentValue = 10
                });
                await dbContext.SaveChangesAsync(ct);
            }
            else if (seq.CurrentValue < 10)
            {
                seq.CurrentValue = 10;
                await dbContext.SaveChangesAsync(ct);
            }
        }

        // Consultations + Vitals
        var consultSpecs = new (string ConNum, string OpdNum, string Diagnosis, string Plan, ConsultationStatus Status, decimal Temp, int Sys, int Dia, int Pulse, decimal Spo2)[]
        {
            ("CON-1001", "OPD-1001", "Mild Dyslipidemia & Stress-Induced Angina", "Start Atorvastatin 20mg HS, ECG & Lipid Profile ordered.", ConsultationStatus.Completed, 36.8m, 134, 86, 82, 98.5m),
            ("CON-1002", "OPD-1002", "Acute Viral Pharyngitis", "Symptomatic Paracetamol 650mg PRN, hydration & CBC ordered.", ConsultationStatus.Completed, 38.2m, 118, 76, 94, 98.0m),
            ("CON-1003", "OPD-1003", "Essential Hypertension (Controlled)", "Continue lifestyle modification and follow up in 4 weeks.", ConsultationStatus.Draft, 36.7m, 138, 88, 76, 99.0m)
        };

        var existingConsults = await dbContext.Consultations
            .Where(c => c.HospitalId == hospitalId)
            .ToDictionaryAsync(c => c.ConsultationNumber, StringComparer.OrdinalIgnoreCase, ct);

        var addedConsults = false;
        foreach (var c in consultSpecs)
        {
            if (existingConsults.ContainsKey(c.ConNum))
                continue;

            var reg = existingRegs[c.OpdNum];
            var consult = new Consultation
            {
                HospitalId = hospitalId,
                BranchId = reg.BranchId,
                DepartmentId = reg.DepartmentId,
                DoctorId = reg.DoctorId,
                PatientId = reg.PatientId,
                OpdRegistrationId = reg.Id,
                AppointmentId = reg.AppointmentId,
                ConsultationNumber = c.ConNum,
                ConsultationDateUtc = nowUtc.AddHours(-1),
                ChiefComplaint = reg.ChiefComplaint ?? "OPD consultation",
                Symptoms = "Evaluated during outpatient clinic session.",
                ClinicalObservations = "Patient alert, oriented, cooperative.",
                ExaminationNotes = "Systemic cardiovascular and respiratory exam documented.",
                PreliminaryDiagnosis = c.Diagnosis,
                DoctorNotes = c.Plan,
                Status = c.Status,
                CompletedAtUtc = c.Status == ConsultationStatus.Completed ? nowUtc.AddMinutes(-20) : null,
                CompletedBy = c.Status == ConsultationStatus.Completed ? "doctor" : null
            };
            consult.Vitals = new ConsultationVitals
            {
                TemperatureCelsius = c.Temp,
                SystolicBp = c.Sys,
                DiastolicBp = c.Dia,
                PulseRate = c.Pulse,
                RespiratoryRate = 18,
                SpO2Percent = c.Spo2,
                WeightKg = 72.5m,
                HeightCm = 171m,
                RecordedAtUtc = nowUtc.AddMinutes(-40),
                RecordedBy = "nurse"
            };
            dbContext.Consultations.Add(consult);
            existingConsults[c.ConNum] = consult;
            addedConsults = true;
        }
        if (addedConsults)
            await dbContext.SaveChangesAsync(ct);

        return (existingAppts, existingConsults);
    }

    private static async Task<(Dictionary<string, Prescription> Prescriptions, Dictionary<string, Admission> Admissions, Dictionary<string, EmergencyCase> EmergencyCases)>
        EnsureClinicalInpatientAndEmergencyAsync(
            HmsDbContext dbContext,
            Guid hospitalId,
            Guid mainBranchId,
            Guid eastBranchId,
            Dictionary<string, Department> depts,
            Dictionary<string, Doctor> doctors,
            Dictionary<string, Patient> patients,
            Dictionary<string, Consultation> consultations,
            Dictionary<string, AppUser> usersByName,
            DateTime nowUtc,
            DateOnly today,
            CancellationToken ct)
    {
        // Patient Allergies
        if (!await dbContext.PatientAllergies.AnyAsync(a => a.HospitalId == hospitalId, ct))
        {
            dbContext.PatientAllergies.AddRange(
                new PatientAllergy
                {
                    HospitalId = hospitalId,
                    PatientId = patients["MRN-1001"].Id,
                    Allergen = "Penicillin",
                    AllergyType = "Drug",
                    Severity = AllergySeverity.Moderate,
                    Reaction = "Maculopapular skin rash",
                    RecordedAtUtc = nowUtc.AddDays(-8),
                    RecordedBy = "doctor"
                },
                new PatientAllergy
                {
                    HospitalId = hospitalId,
                    PatientId = patients["MRN-1004"].Id,
                    Allergen = "Sulfonamides",
                    AllergyType = "Drug",
                    Severity = AllergySeverity.Severe,
                    Reaction = "Bronchospasm and urticaria",
                    RecordedAtUtc = nowUtc.AddDays(-2),
                    RecordedBy = "specialist"
                });
            await dbContext.SaveChangesAsync(ct);
        }

        // Clinical EMR Records
        if (!await dbContext.ClinicalRecords.AnyAsync(r => r.HospitalId == hospitalId, ct))
        {
            var c1 = consultations["CON-1001"];
            var emr1 = new ClinicalRecord
            {
                HospitalId = hospitalId,
                BranchId = c1.BranchId,
                DepartmentId = c1.DepartmentId,
                PatientId = c1.PatientId,
                DoctorId = c1.DoctorId,
                ConsultationId = c1.Id,
                RecordNumber = "EMR-1001",
                RecordType = "CardiologyConsultation",
                Title = "Initial Cardiology Evaluation — Aarav Sharma",
                PresentComplaints = "Intermittent chest tightness on exertion over 3 days.",
                MedicalHistory = "Borderline dyslipidemia diagnosed 2024.",
                ExaminationFindings = "BP 134/86 mmHg, S1 S2 normal, no murmurs.",
                Diagnosis = "Mild Dyslipidemia & Effort Angina — Rule out CAD",
                TreatmentPlan = "Atorvastatin 20mg daily, Pantoprazole 40mg, fasting lipid profile.",
                CurrentVersionNumber = 1,
                Status = ClinicalRecordStatus.Signed,
                SignedAtUtc = nowUtc.AddDays(-1),
                SignedBy = "Vikram Mehta"
            };
            emr1.Versions.Add(new ClinicalRecordVersion
            {
                VersionNumber = 1,
                Title = emr1.Title,
                PresentComplaints = emr1.PresentComplaints,
                Diagnosis = emr1.Diagnosis,
                TreatmentPlan = emr1.TreatmentPlan,
                StatusAtVersion = ClinicalRecordStatus.Signed,
                ChangeType = "SignedInitial",
                AuthoredBy = "Vikram Mehta",
                AuthoredAtUtc = nowUtc.AddDays(-1)
            });

            var c2 = consultations["CON-1002"];
            var emr2 = new ClinicalRecord
            {
                HospitalId = hospitalId,
                BranchId = c2.BranchId,
                DepartmentId = c2.DepartmentId,
                PatientId = c2.PatientId,
                DoctorId = c2.DoctorId,
                ConsultationId = c2.Id,
                RecordNumber = "EMR-1002",
                RecordType = "OutpatientNote",
                Title = "OPD Clinical Note — Priya Nair",
                PresentComplaints = "Low-grade fever (100.8 F) and throat discomfort.",
                ExaminationFindings = "Pharyngeal erythema, chest clear bilaterally.",
                Diagnosis = "Acute Viral Pharyngitis",
                TreatmentPlan = "Paracetamol 650mg SOS, warm saline gargles, CBC ordered.",
                CurrentVersionNumber = 1,
                Status = ClinicalRecordStatus.Draft
            };
            emr2.Versions.Add(new ClinicalRecordVersion
            {
                VersionNumber = 1,
                Title = emr2.Title,
                PresentComplaints = emr2.PresentComplaints,
                Diagnosis = emr2.Diagnosis,
                TreatmentPlan = emr2.TreatmentPlan,
                StatusAtVersion = ClinicalRecordStatus.Draft,
                ChangeType = "InitialDraft",
                AuthoredBy = "Ananya Nair",
                AuthoredAtUtc = nowUtc.AddHours(-1)
            });

            dbContext.ClinicalRecords.AddRange(emr1, emr2);
            await dbContext.SaveChangesAsync(ct);
        }

        // Electronic Prescriptions
        var existingRx = await dbContext.Prescriptions
            .Where(p => p.HospitalId == hospitalId)
            .ToDictionaryAsync(p => p.PrescriptionNumber, StringComparer.OrdinalIgnoreCase, ct);

        if (existingRx.Count == 0)
        {
            var c1 = consultations["CON-1001"];
            var rx1 = new Prescription
            {
                HospitalId = hospitalId,
                BranchId = c1.BranchId,
                DepartmentId = c1.DepartmentId,
                PatientId = c1.PatientId,
                DoctorId = c1.DoctorId,
                ConsultationId = c1.Id,
                PrescriptionNumber = "RX-1001",
                PrescribedAtUtc = nowUtc.AddDays(-2),
                Status = PrescriptionStatus.Dispensed,
                AllergyWarningAcknowledged = true,
                WarningSummary = "Penicillin allergy documented; non-beta-lactam regimen verified.",
                ApprovedAtUtc = nowUtc.AddDays(-2),
                ApprovedBy = "Vikram Mehta",
                Notes = "Take Atorvastatin at bedtime."
            };
            rx1.Items.Add(new PrescriptionItem
            {
                MedicineName = "Atorvastatin 20mg",
                GenericName = "Atorvastatin",
                Strength = "20mg",
                DosageForm = "Tablet",
                Dosage = "1 Tablet",
                Route = "Oral",
                Frequency = "0-0-1 (HS)",
                DurationDays = 30,
                Quantity = 30,
                DispensedQuantity = 30
            });
            rx1.Items.Add(new PrescriptionItem
            {
                MedicineName = "Pantoprazole 40mg",
                GenericName = "Pantoprazole",
                Strength = "40mg",
                DosageForm = "Tablet",
                Dosage = "1 Tablet",
                Route = "Oral",
                Frequency = "1-0-0 (Before Breakfast)",
                DurationDays = 15,
                Quantity = 15,
                DispensedQuantity = 15
            });

            var c2 = consultations["CON-1002"];
            var rx2 = new Prescription
            {
                HospitalId = hospitalId,
                BranchId = c2.BranchId,
                DepartmentId = c2.DepartmentId,
                PatientId = c2.PatientId,
                DoctorId = c2.DoctorId,
                ConsultationId = c2.Id,
                PrescriptionNumber = "RX-1002",
                PrescribedAtUtc = nowUtc.AddHours(-1),
                Status = PrescriptionStatus.Approved,
                ApprovedAtUtc = nowUtc.AddMinutes(-45),
                ApprovedBy = "Ananya Nair",
                Notes = "Ready for pharmacy dispensing."
            };
            rx2.Items.Add(new PrescriptionItem
            {
                MedicineName = "Paracetamol 650mg",
                GenericName = "Paracetamol",
                Strength = "650mg",
                DosageForm = "Tablet",
                Dosage = "1 Tablet",
                Route = "Oral",
                Frequency = "1-0-1 (SOS Fever)",
                DurationDays = 5,
                Quantity = 10,
                DispensedQuantity = 0
            });

            dbContext.Prescriptions.AddRange(rx1, rx2);
            await dbContext.SaveChangesAsync(ct);
            existingRx[rx1.PrescriptionNumber] = rx1;
            existingRx[rx2.PrescriptionNumber] = rx2;
        }

        // Wards, Rooms, Beds
        var wards = await dbContext.Wards.Where(w => w.HospitalId == hospitalId).ToDictionaryAsync(w => w.Code, StringComparer.OrdinalIgnoreCase, ct);
        var beds = await dbContext.Beds.Where(b => b.HospitalId == hospitalId).ToDictionaryAsync(b => b.BedNumber, StringComparer.OrdinalIgnoreCase, ct);

        if (wards.Count == 0)
        {
            var wardSpecs = new (string Code, string Name, string Cat, string Floor, Guid BranchId, string DeptCode, int Cap, decimal Rate, string[] BedNums)[]
            {
                ("WARD-GEN", "General Medical Ward A", "General Ward", "2nd Floor", mainBranchId, "GEN", 4, 1800m, ["GEN-201", "GEN-202", "GEN-203", "GEN-204"]),
                ("WARD-ICU", "Intensive Care Unit (ICU)", "ICU", "3rd Floor", mainBranchId, "ICU", 4, 7500m, ["ICU-301", "ICU-302", "ICU-303", "ICU-304"]),
                ("WARD-PVT", "Executive Private Suites", "Private Suite", "4th Floor", mainBranchId, "CARD", 4, 5200m, ["PVT-401", "PVT-402", "PVT-403", "PVT-404"])
            };

            foreach (var ws in wardSpecs)
            {
                var ward = new Ward
                {
                    HospitalId = hospitalId,
                    BranchId = ws.BranchId,
                    DepartmentId = depts[ws.DeptCode].Id,
                    Code = ws.Code,
                    Name = ws.Name,
                    WardCategory = ws.Cat,
                    Floor = ws.Floor,
                    TotalCapacity = ws.Cap,
                    Description = $"{ws.Name} equipped with central oxygen and nurse call.",
                    IsActive = true
                };
                var room = new Room
                {
                    HospitalId = hospitalId,
                    BranchId = ws.BranchId,
                    Ward = ward,
                    RoomNumber = $"{ws.Code}-R1",
                    RoomType = ws.Cat,
                    DailyCharge = ws.Rate,
                    IsActive = true
                };
                dbContext.Wards.Add(ward);
                dbContext.Rooms.Add(room);
                wards[ws.Code] = ward;

                foreach (var bn in ws.BedNums)
                {
                    var bed = new Bed
                    {
                        HospitalId = hospitalId,
                        BranchId = ws.BranchId,
                        Ward = ward,
                        Room = room,
                        BedNumber = bn,
                        BedCategory = ws.Cat,
                        DailyRate = ws.Rate,
                        Status = bn == "GEN-204" ? BedStatus.Cleaning : BedStatus.Available,
                        IsActive = true
                    };
                    dbContext.Beds.Add(bed);
                    beds[bn] = bed;
                }
            }
            await dbContext.SaveChangesAsync(ct);
        }

        // Emergency Cases
        var existingEr = await dbContext.EmergencyCases
            .Where(e => e.HospitalId == hospitalId)
            .ToDictionaryAsync(e => e.EmergencyNumber, StringComparer.OrdinalIgnoreCase, ct);

        if (existingEr.Count == 0)
        {
            usersByName.TryGetValue("nurse", out var nurseUser);

            var er1 = new EmergencyCase
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["EMERG"].Id,
                PatientId = patients["MRN-1004"].Id,
                PatientName = patients["MRN-1004"].FullName,
                ContactNumber = patients["MRN-1004"].ContactNumber,
                EmergencyNumber = "ER-1001",
                ArrivalDateTimeUtc = nowUtc.AddHours(-18),
                ArrivalMode = "Ambulance",
                TriageCategory = TriageLevel.ResuscitationRed,
                ChiefComplaint = "Acute chest pain with diaphoresis and hypotension",
                AssignedDoctorId = doctors["DOC-1005"].Id,
                AssignedNurseUserId = nurseUser?.Id,
                InitialAssessmentNotes = "12-lead ECG shows ST elevation; troponin drawn STAT.",
                TreatmentNotes = "IV access secured, dual antiplatelet loading, stabilized for ICU.",
                Status = EmergencyStatus.AdmittedToIpd
            };
            er1.TriageAssessments.Add(new TriageAssessment
            {
                TriageLevel = TriageLevel.ResuscitationRed,
                TemperatureCelsius = 36.5m,
                SystolicBp = 88,
                DiastolicBp = 58,
                PulseRate = 112,
                RespiratoryRate = 24,
                SpO2Percent = 91.0m,
                ConsciousnessLevel = "Alert",
                AllergiesFlagged = "Sulfonamides (Severe)",
                AssessmentNotes = "Immediate resuscitation bay transfer.",
                AssessedAtUtc = nowUtc.AddHours(-18),
                AssessedBy = "emergency_department_staff"
            });

            var er2 = new EmergencyCase
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["EMERG"].Id,
                PatientId = patients["MRN-1006"].Id,
                PatientName = patients["MRN-1006"].FullName,
                ContactNumber = patients["MRN-1006"].ContactNumber,
                EmergencyNumber = "ER-1002",
                ArrivalDateTimeUtc = nowUtc.AddHours(-2),
                ArrivalMode = "Walk-In",
                TriageCategory = TriageLevel.EmergentOrange,
                ChiefComplaint = "Right ankle sprain after staircase fall",
                AssignedDoctorId = doctors["DOC-1005"].Id,
                AssignedNurseUserId = nurseUser?.Id,
                InitialAssessmentNotes = "Moderate swelling over lateral malleolus; X-ray requested.",
                Status = EmergencyStatus.UnderTreatment
            };
            er2.TriageAssessments.Add(new TriageAssessment
            {
                TriageLevel = TriageLevel.EmergentOrange,
                TemperatureCelsius = 36.8m,
                SystolicBp = 122,
                DiastolicBp = 78,
                PulseRate = 92,
                RespiratoryRate = 18,
                SpO2Percent = 99.0m,
                ConsciousnessLevel = "Alert",
                AssessedAtUtc = nowUtc.AddHours(-2),
                AssessedBy = "emergency_department_staff"
            });

            dbContext.EmergencyCases.AddRange(er1, er2);
            await dbContext.SaveChangesAsync(ct);
            existingEr[er1.EmergencyNumber] = er1;
            existingEr[er2.EmergencyNumber] = er2;
        }

        // Inpatient Admissions, BedAssignments, Nursing & Discharge Summary
        var existingAdm = await dbContext.Admissions
            .Where(a => a.HospitalId == hospitalId)
            .ToDictionaryAsync(a => a.AdmissionNumber, StringComparer.OrdinalIgnoreCase, ct);

        if (existingAdm.Count == 0)
        {
            usersByName.TryGetValue("nurse", out var nurseUser);
            var nurseUid = nurseUser?.Id ?? Guid.Empty;

            var icuBed = beds["ICU-301"];
            var pvtBed = beds["PVT-401"];
            var genBed = beds["GEN-201"];

            var adm1 = new Admission
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["ICU"].Id,
                DoctorId = doctors["DOC-1001"].Id,
                PatientId = patients["MRN-1004"].Id,
                EmergencyCaseId = existingEr["ER-1001"].Id,
                AdmissionNumber = "ADM-1001",
                AdmissionDateUtc = nowUtc.AddHours(-16),
                ExpectedDischargeDate = today.AddDays(4),
                AdmissionType = AdmissionType.Emergency,
                Status = AdmissionStatus.Admitted,
                CurrentWardId = icuBed.WardId,
                CurrentBedId = icuBed.Id,
                AdmittingDiagnosis = "Acute Coronary Syndrome — ICU Monitoring",
                AdmissionNotes = "Transferred from Emergency Bay 1 after stabilization.",
                ApprovedBy = "Vikram Mehta",
                ApprovedAtUtc = nowUtc.AddHours(-16)
            };

            var adm2 = new Admission
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["SURG"].Id,
                DoctorId = doctors["DOC-1003"].Id,
                PatientId = patients["MRN-1005"].Id,
                AdmissionNumber = "ADM-1002",
                AdmissionDateUtc = nowUtc.AddDays(-2),
                ExpectedDischargeDate = today,
                AdmissionType = AdmissionType.Planned,
                Status = AdmissionStatus.DischargePlanned,
                CurrentWardId = pvtBed.WardId,
                CurrentBedId = pvtBed.Id,
                AdmittingDiagnosis = "Symptomatic Cholelithiasis (Post Lap-Chole)",
                AdmissionNotes = "Post-op recovery uncomplicated, tolerating oral diet.",
                ApprovedBy = "Rajeshwar Kulkarni",
                ApprovedAtUtc = nowUtc.AddDays(-2)
            };

            var adm3 = new Admission
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["GEN"].Id,
                DoctorId = doctors["DOC-1002"].Id,
                PatientId = patients["MRN-1007"].Id,
                AdmissionNumber = "ADM-1003",
                AdmissionDateUtc = nowUtc.AddDays(-6),
                ExpectedDischargeDate = today.AddDays(-3),
                AdmissionType = AdmissionType.Direct,
                Status = AdmissionStatus.Discharged,
                CurrentWardId = genBed.WardId,
                CurrentBedId = null,
                AdmittingDiagnosis = "Community Acquired Pneumonia (Resolved)",
                ApprovedBy = "Ananya Nair",
                ApprovedAtUtc = nowUtc.AddDays(-6),
                ActualDischargeDateUtc = nowUtc.AddDays(-3),
                DischargedBy = "Ananya Nair"
            };

            dbContext.Admissions.AddRange(adm1, adm2, adm3);
            await dbContext.SaveChangesAsync(ct);

            existingEr["ER-1001"].LinkedAdmissionId = adm1.Id;

            icuBed.Status = BedStatus.Occupied;
            icuBed.CurrentAdmissionId = adm1.Id;
            pvtBed.Status = BedStatus.Occupied;
            pvtBed.CurrentAdmissionId = adm2.Id;

            dbContext.BedAssignments.AddRange(
                new BedAssignment { HospitalId = hospitalId, AdmissionId = adm1.Id, WardId = icuBed.WardId, BedId = icuBed.Id, AssignedAtUtc = adm1.AdmissionDateUtc, AssignedBy = "icu_staff", IsCurrent = true },
                new BedAssignment { HospitalId = hospitalId, AdmissionId = adm2.Id, WardId = pvtBed.WardId, BedId = pvtBed.Id, AssignedAtUtc = adm2.AdmissionDateUtc, AssignedBy = "ward_in_charge", IsCurrent = true },
                new BedAssignment { HospitalId = hospitalId, AdmissionId = adm3.Id, WardId = genBed.WardId, BedId = genBed.Id, AssignedAtUtc = adm3.AdmissionDateUtc, ReleasedAtUtc = adm3.ActualDischargeDateUtc, AssignedBy = "nurse", IsCurrent = false }
            );

            dbContext.IpdProgressNotes.AddRange(
                new IpdProgressNote { HospitalId = hospitalId, AdmissionId = adm1.Id, DoctorId = doctors["DOC-1001"].Id, PatientId = adm1.PatientId, NoteDateUtc = nowUtc.AddHours(-4), NoteType = "MorningRound", ClinicalSummary = "Hemodynamically stable overnight; repeat Troponin trending down.", Assessment = "Improving", Plan = "Continue heparin infusion & telemetry.", RecordedBy = "Vikram Mehta" },
                new IpdProgressNote { HospitalId = hospitalId, AdmissionId = adm2.Id, DoctorId = doctors["DOC-1003"].Id, PatientId = adm2.PatientId, NoteDateUtc = nowUtc.AddHours(-6), NoteType = "PostOpCheck", ClinicalSummary = "Port sites clean and dry, afebrile, ambulating well.", Assessment = "Fit for discharge", Plan = "Initiate multi-department discharge clearances.", RecordedBy = "Rajeshwar Kulkarni" }
            );

            dbContext.DischargeSummaries.AddRange(
                new DischargeSummary
                {
                    HospitalId = hospitalId,
                    AdmissionId = adm2.Id,
                    PatientId = adm2.PatientId,
                    DoctorId = adm2.DoctorId,
                    SummaryNumber = "DCS-1001",
                    DoctorCleared = true,
                    DoctorClearedBy = "Rajeshwar Kulkarni",
                    DoctorClearedAtUtc = nowUtc.AddHours(-3),
                    NursingCleared = true,
                    NursingClearedBy = "Lakshmi Nair",
                    NursingClearedAtUtc = nowUtc.AddHours(-2),
                    PharmacyCleared = false,
                    BillingCleared = false,
                    FinalDiagnosis = "Cholelithiasis — S/P Laparoscopic Cholecystectomy",
                    TreatmentGiven = "Laparoscopic cholecystectomy under GA; post-op analgesia.",
                    ConditionAtDischarge = "Stable",
                    FollowUpInstructions = "Surgical OPD stitch review after 7 days."
                },
                new DischargeSummary
                {
                    HospitalId = hospitalId,
                    AdmissionId = adm3.Id,
                    PatientId = adm3.PatientId,
                    DoctorId = adm3.DoctorId,
                    SummaryNumber = "DCS-1002",
                    DoctorCleared = true,
                    DoctorClearedBy = "Ananya Nair",
                    DoctorClearedAtUtc = nowUtc.AddDays(-3),
                    NursingCleared = true,
                    NursingClearedBy = "Lakshmi Nair",
                    NursingClearedAtUtc = nowUtc.AddDays(-3),
                    PharmacyCleared = true,
                    PharmacyClearedBy = "Rohan Kulkarni",
                    PharmacyClearedAtUtc = nowUtc.AddDays(-3),
                    BillingCleared = true,
                    BillingClearedBy = "Priya Menon",
                    BillingClearedAtUtc = nowUtc.AddDays(-3),
                    FinalDiagnosis = "Right Lower Lobe Pneumonia (Resolved)",
                    TreatmentGiven = "IV Ceftriaxone & nebulization.",
                    ConditionAtDischarge = "Recovered",
                    FollowUpInstructions = "Review with Chest X-Ray in 2 weeks.",
                    IsFinalized = true,
                    FinalizedAtUtc = nowUtc.AddDays(-3),
                    FinalizedBy = "Ananya Nair"
                }
            );

            dbContext.NursingAssignments.AddRange(
                new NursingAssignment { HospitalId = hospitalId, AdmissionId = adm1.Id, NurseUserId = nurseUid, NurseName = "Lakshmi Nair", ShiftName = "Day", AssignedFromUtc = nowUtc.AddHours(-6), HandoverNotes = "Continuous ECG & q2h vitals monitoring." },
                new NursingAssignment { HospitalId = hospitalId, AdmissionId = adm2.Id, NurseUserId = nurseUid, NurseName = "Lakshmi Nair", ShiftName = "Day", AssignedFromUtc = nowUtc.AddHours(-6), HandoverNotes = "Discharge education checklist prepared." }
            );

            dbContext.NursingVitalRecords.AddRange(
                new NursingVitalRecord { HospitalId = hospitalId, AdmissionId = adm1.Id, PatientId = adm1.PatientId, RecordedAtUtc = nowUtc.AddHours(-1), TemperatureCelsius = 36.8m, SystolicBp = 112, DiastolicBp = 74, PulseRate = 84, RespiratoryRate = 18, SpO2Percent = 97.5m, IntakeMl = 1200, OutputMl = 950, PainScore = 2, FallRiskLevel = "High", RecordedBy = "Lakshmi Nair" },
                new NursingVitalRecord { HospitalId = hospitalId, AdmissionId = adm2.Id, PatientId = adm2.PatientId, RecordedAtUtc = nowUtc.AddHours(-2), TemperatureCelsius = 36.7m, SystolicBp = 120, DiastolicBp = 78, PulseRate = 76, RespiratoryRate = 16, SpO2Percent = 99.0m, PainScore = 1, FallRiskLevel = "Low", RecordedBy = "Lakshmi Nair" }
            );

            dbContext.NursingNotes.Add(new NursingNote
            {
                HospitalId = hospitalId,
                AdmissionId = adm1.Id,
                PatientId = adm1.PatientId,
                NoteCategory = "ICU Observation",
                Notes = "Patient comfortable on 2L O2 nasal prongs; urine output adequate.",
                RecordedAtUtc = nowUtc.AddHours(-1),
                RecordedBy = "Lakshmi Nair"
            });

            dbContext.MedicationAdministrationRecords.AddRange(
                new MedicationAdministrationRecord { HospitalId = hospitalId, AdmissionId = adm1.Id, PatientId = adm1.PatientId, MedicationName = "Enoxaparin 40mg", Dosage = "0.4 mL", Route = "Subcutaneous", ScheduledTimeUtc = nowUtc.AddHours(-4), AdministeredAtUtc = nowUtc.AddHours(-4), Status = MarStatus.Administered, AdministeredBy = "Lakshmi Nair" },
                new MedicationAdministrationRecord { HospitalId = hospitalId, AdmissionId = adm1.Id, PatientId = adm1.PatientId, MedicationName = "Atorvastatin 40mg", Dosage = "1 Tab", Route = "Oral", ScheduledTimeUtc = nowUtc.AddHours(2), Status = MarStatus.Scheduled, Notes = "Due tonight 21:00 IST" }
            );

            await dbContext.SaveChangesAsync(ct);
            existingAdm[adm1.AdmissionNumber] = adm1;
            existingAdm[adm2.AdmissionNumber] = adm2;
            existingAdm[adm3.AdmissionNumber] = adm3;
        }

        return (existingRx, existingAdm, existingEr);
    }

    private static async Task<(Dictionary<string, LabOrder> LabOrders, Dictionary<string, RadiologyOrder> RadiologyOrders)>
        EnsureDiagnosticsAsync(
            HmsDbContext dbContext,
            Guid hospitalId,
            Guid mainBranchId,
            Dictionary<string, Department> depts,
            Dictionary<string, Doctor> doctors,
            Dictionary<string, Patient> patients,
            Dictionary<string, Consultation> consultations,
            Dictionary<string, Admission> admissions,
            Dictionary<string, AppUser> usersByName,
            DateTime nowUtc,
            CancellationToken ct)
    {
        var tests = await dbContext.LabTestMasters.Where(t => t.HospitalId == hospitalId).ToDictionaryAsync(t => t.Code, StringComparer.OrdinalIgnoreCase, ct);
        if (tests.Count == 0)
        {
            var testList = new LabTestMaster[]
            {
                new() { HospitalId = hospitalId, Code = "LAB-HB", Name = "Hemoglobin (Hb)", Category = "Hematology", SampleType = "Whole Blood", ContainerType = "EDTA Lavender", Price = 250m, TurnaroundHours = 2, Unit = "g/dL", NormalRangeLow = 12.0m, NormalRangeHigh = 16.5m, CriticalLow = 7.0m, CriticalHigh = 20.0m, ReferenceRangeText = "12.0 - 16.5 g/dL" },
                new() { HospitalId = hospitalId, Code = "LAB-K", Name = "Serum Potassium (K+)", Category = "Biochemistry", SampleType = "Serum", ContainerType = "SST Gold", Price = 350m, TurnaroundHours = 2, Unit = "mmol/L", NormalRangeLow = 3.5m, NormalRangeHigh = 5.1m, CriticalLow = 2.8m, CriticalHigh = 6.0m, ReferenceRangeText = "3.5 - 5.1 mmol/L" },
                new() { HospitalId = hospitalId, Code = "LAB-GLU", Name = "Fasting Blood Glucose", Category = "Biochemistry", SampleType = "Plasma", ContainerType = "Fluoride Grey", Price = 180m, TurnaroundHours = 2, Unit = "mg/dL", NormalRangeLow = 70m, NormalRangeHigh = 100m, CriticalLow = 45m, CriticalHigh = 450m, ReferenceRangeText = "70 - 100 mg/dL" },
                new() { HospitalId = hospitalId, Code = "LAB-CHOL", Name = "Total Cholesterol", Category = "Biochemistry", SampleType = "Serum", ContainerType = "SST Gold", Price = 450m, TurnaroundHours = 4, Unit = "mg/dL", NormalRangeLow = 120m, NormalRangeHigh = 200m, CriticalLow = 50m, CriticalHigh = 350m, ReferenceRangeText = "< 200 mg/dL" },
                new() { HospitalId = hospitalId, Code = "LAB-CR", Name = "Serum Creatinine", Category = "Biochemistry", SampleType = "Serum", ContainerType = "SST Gold", Price = 320m, TurnaroundHours = 3, Unit = "mg/dL", NormalRangeLow = 0.6m, NormalRangeHigh = 1.3m, CriticalLow = 0.2m, CriticalHigh = 5.0m, ReferenceRangeText = "0.6 - 1.3 mg/dL" }
            };
            dbContext.LabTestMasters.AddRange(testList);
            await dbContext.SaveChangesAsync(ct);
            foreach (var t in testList) tests[t.Code] = t;

            var profile = new LabTestProfile
            {
                HospitalId = hospitalId,
                ProfileCode = "PROF-METABOLIC",
                Name = "Basic Cardiac & Metabolic Panel",
                Category = "Biochemistry",
                Price = 890m,
                Description = "Includes Glucose, Potassium, Creatinine & Cholesterol."
            };
            profile.Items.Add(new LabTestProfileItem { LabTestMasterId = tests["LAB-GLU"].Id, DisplayOrder = 1 });
            profile.Items.Add(new LabTestProfileItem { LabTestMasterId = tests["LAB-K"].Id, DisplayOrder = 2 });
            profile.Items.Add(new LabTestProfileItem { LabTestMasterId = tests["LAB-CR"].Id, DisplayOrder = 3 });
            profile.Items.Add(new LabTestProfileItem { LabTestMasterId = tests["LAB-CHOL"].Id, DisplayOrder = 4 });
            dbContext.LabTestProfiles.Add(profile);
            await dbContext.SaveChangesAsync(ct);
        }

        var existingLabOrders = await dbContext.LabOrders.Where(o => o.HospitalId == hospitalId).ToDictionaryAsync(o => o.OrderNumber, StringComparer.OrdinalIgnoreCase, ct);
        if (existingLabOrders.Count == 0)
        {
            var lo1 = new LabOrder
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["CARD"].Id,
                PatientId = patients["MRN-1001"].Id,
                DoctorId = doctors["DOC-1001"].Id,
                ConsultationId = consultations["CON-1001"].Id,
                OrderNumber = "LAB-1001",
                Priority = DiagnosticPriority.Routine,
                ClinicalNotes = "Fasting metabolic & lipid evaluation",
                Status = LabOrderStatus.Approved,
                OrderedAtUtc = nowUtc.AddDays(-2),
                CollectedAtUtc = nowUtc.AddDays(-2).AddMinutes(20),
                VerifiedAtUtc = nowUtc.AddDays(-2).AddHours(3),
                ApprovedAtUtc = nowUtc.AddDays(-2).AddHours(4),
                ApprovedBy = "Dr. Shalini Rao"
            };
            lo1.Items.Add(new LabOrderItem
            {
                HospitalId = hospitalId,
                LabTestMasterId = tests["LAB-CHOL"].Id,
                TestCode = "LAB-CHOL",
                TestName = tests["LAB-CHOL"].Name,
                SampleType = "Serum",
                Barcode = "BC-100101",
                UnitPrice = tests["LAB-CHOL"].Price,
                Unit = "mg/dL",
                NormalRangeLow = 120m,
                NormalRangeHigh = 200m,
                ReferenceRangeText = "< 200 mg/dL",
                SampleStatus = LabSampleStatus.Completed,
                SampleCollectedAtUtc = lo1.CollectedAtUtc,
                SampleCollectedBy = "Deepak Joshi",
                NumericResult = 218m,
                ResultValue = "218 mg/dL",
                AbnormalFlag = LabAbnormalFlag.High,
                ResultStatus = LabResultStatus.Approved,
                ProcessedAtUtc = nowUtc.AddDays(-2).AddHours(2),
                ProcessedBy = "Deepak Joshi",
                IsVerified = true,
                VerifiedAtUtc = lo1.VerifiedAtUtc,
                VerifiedBy = "Deepak Joshi",
                IsApproved = true,
                ApprovedAtUtc = lo1.ApprovedAtUtc,
                ApprovedBy = "Dr. Shalini Rao"
            });

            var lo2 = new LabOrder
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["ICU"].Id,
                PatientId = patients["MRN-1004"].Id,
                DoctorId = doctors["DOC-1001"].Id,
                AdmissionId = admissions["ADM-1001"].Id,
                OrderNumber = "LAB-1002",
                Priority = DiagnosticPriority.Stat,
                ClinicalNotes = "ICU Serum Electrolytes STAT",
                Status = LabOrderStatus.Verified,
                OrderedAtUtc = nowUtc.AddHours(-3),
                CollectedAtUtc = nowUtc.AddHours(-2).AddMinutes(-45),
                VerifiedAtUtc = nowUtc.AddHours(-1)
            };
            var kItem = new LabOrderItem
            {
                HospitalId = hospitalId,
                LabTestMasterId = tests["LAB-K"].Id,
                TestCode = "LAB-K",
                TestName = tests["LAB-K"].Name,
                SampleType = "Serum",
                Barcode = "BC-100102",
                UnitPrice = tests["LAB-K"].Price,
                Unit = "mmol/L",
                NormalRangeLow = 3.5m,
                NormalRangeHigh = 5.1m,
                CriticalLow = 2.8m,
                CriticalHigh = 6.0m,
                ReferenceRangeText = "3.5 - 5.1 mmol/L",
                SampleStatus = LabSampleStatus.Completed,
                SampleCollectedAtUtc = lo2.CollectedAtUtc,
                SampleCollectedBy = "Deepak Joshi",
                NumericResult = 6.4m,
                ResultValue = "6.4 mmol/L",
                AbnormalFlag = LabAbnormalFlag.CriticalHigh,
                ResultStatus = LabResultStatus.Verified,
                ProcessedAtUtc = nowUtc.AddHours(-2),
                ProcessedBy = "Deepak Joshi",
                IsVerified = true,
                VerifiedAtUtc = nowUtc.AddHours(-1),
                VerifiedBy = "Dr. Shalini Rao"
            };
            lo2.Items.Add(kItem);

            var lo3 = new LabOrder
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["GEN"].Id,
                PatientId = patients["MRN-1002"].Id,
                DoctorId = doctors["DOC-1002"].Id,
                ConsultationId = consultations["CON-1002"].Id,
                OrderNumber = "LAB-1003",
                Priority = DiagnosticPriority.Routine,
                ClinicalNotes = "Fever workup hemoglobin",
                Status = LabOrderStatus.SampleCollected,
                OrderedAtUtc = nowUtc.AddMinutes(-50),
                CollectedAtUtc = nowUtc.AddMinutes(-30)
            };
            lo3.Items.Add(new LabOrderItem
            {
                HospitalId = hospitalId,
                LabTestMasterId = tests["LAB-HB"].Id,
                TestCode = "LAB-HB",
                TestName = tests["LAB-HB"].Name,
                SampleType = "Whole Blood",
                Barcode = "BC-100103",
                UnitPrice = tests["LAB-HB"].Price,
                Unit = "g/dL",
                NormalRangeLow = 12.0m,
                NormalRangeHigh = 16.5m,
                SampleStatus = LabSampleStatus.Collected,
                SampleCollectedAtUtc = lo3.CollectedAtUtc,
                SampleCollectedBy = "Deepak Joshi",
                ResultStatus = LabResultStatus.Pending
            });

            dbContext.LabOrders.AddRange(lo1, lo2, lo3);
            await dbContext.SaveChangesAsync(ct);

            dbContext.LabCriticalAlerts.Add(new LabCriticalAlert
            {
                HospitalId = hospitalId,
                LabOrderId = lo2.Id,
                LabOrderItemId = kItem.Id,
                PatientId = patients["MRN-1004"].Id,
                TestName = "Serum Potassium (K+)",
                CriticalValue = "6.4 mmol/L",
                ReferenceSummary = "3.5 - 5.1 mmol/L (Critical High > 6.0)",
                Severity = LabAbnormalFlag.CriticalHigh,
                TriggeredAtUtc = nowUtc.AddHours(-1),
                IsAcknowledged = false
            });
            await dbContext.SaveChangesAsync(ct);

            existingLabOrders[lo1.OrderNumber] = lo1;
            existingLabOrders[lo2.OrderNumber] = lo2;
            existingLabOrders[lo3.OrderNumber] = lo3;
        }

        // Radiology Services & Orders
        var radSvcs = await dbContext.RadiologyServiceMasters.Where(r => r.HospitalId == hospitalId).ToDictionaryAsync(r => r.Code, StringComparer.OrdinalIgnoreCase, ct);
        if (radSvcs.Count == 0)
        {
            var svcList = new RadiologyServiceMaster[]
            {
                new() { HospitalId = hospitalId, Code = "RAD-CXR", Name = "Chest X-Ray (PA View)", Modality = "X-Ray", BodyPart = "Chest", Price = 600m, ContrastRequired = false, EstimatedMinutes = 15 },
                new() { HospitalId = hospitalId, Code = "RAD-CTCH", Name = "CT Thorax High Resolution", Modality = "CT", BodyPart = "Chest", Price = 4200m, ContrastRequired = true, PreparationInstructions = "4 hours fasting; check serum creatinine.", EstimatedMinutes = 30 },
                new() { HospitalId = hospitalId, Code = "RAD-MRIB", Name = "MRI Brain Plain", Modality = "MRI", BodyPart = "Brain", Price = 6800m, ContrastRequired = false, PreparationInstructions = "Remove all metallic objects.", EstimatedMinutes = 45 },
                new() { HospitalId = hospitalId, Code = "RAD-USG", Name = "Ultrasound Whole Abdomen", Modality = "Ultrasound", BodyPart = "Abdomen", Price = 1500m, ContrastRequired = false, PreparationInstructions = "Overnight fasting preferred.", EstimatedMinutes = 25 }
            };
            dbContext.RadiologyServiceMasters.AddRange(svcList);
            await dbContext.SaveChangesAsync(ct);
            foreach (var r in svcList) radSvcs[r.Code] = r;
        }

        var existingRadOrders = await dbContext.RadiologyOrders.Where(r => r.HospitalId == hospitalId).ToDictionaryAsync(r => r.OrderNumber, StringComparer.OrdinalIgnoreCase, ct);
        if (existingRadOrders.Count == 0)
        {
            usersByName.TryGetValue("radiologist", out var radUser);
            usersByName.TryGetValue("radiology_technician", out var radTechUser);

            var ro1 = new RadiologyOrder
            {
                HospitalId = hospitalId,
                BranchId = depts["RAD"].BranchId ?? mainBranchId,
                DepartmentId = depts["RAD"].Id,
                PatientId = patients["MRN-1001"].Id,
                DoctorId = doctors["DOC-1001"].Id,
                RadiologyServiceMasterId = radSvcs["RAD-CXR"].Id,
                ConsultationId = consultations["CON-1001"].Id,
                OrderNumber = "RAD-1001",
                AccessionNumber = "ACC-2026-1001",
                Modality = "X-Ray",
                ProcedureName = "Chest X-Ray (PA View)",
                Price = 600m,
                Priority = DiagnosticPriority.Routine,
                ClinicalIndication = "Chest tightness workup",
                Status = RadiologyOrderStatus.Approved,
                OrderedAtUtc = nowUtc.AddDays(-2),
                ScheduledAtUtc = nowUtc.AddDays(-2).AddMinutes(30),
                ScheduledBy = "arjun.menon",
                PerformingTechnicianUserId = radTechUser?.Id,
                AssignedRadiologistUserId = radUser?.Id,
                StudyInstanceUid = "1.2.840.113619.2.55.3.1001",
                PacsStudyUrl = "pacs://hms.local/studies/ACC-2026-1001",
                AcquiredAtUtc = nowUtc.AddDays(-2).AddMinutes(45),
                AcquiredBy = "Arjun Menon"
            };
            ro1.Report = new RadiologyReport
            {
                HospitalId = hospitalId,
                ReportNumber = "RRPT-1001",
                Technique = "Standard PA erect digital chest radiograph.",
                Findings = "Lung fields are clear bilaterally. Cardiothoracic ratio is normal. Costophrenic angles are sharp.",
                Impression = "Normal chest radiograph. No active cardiopulmonary abnormality.",
                Recommendations = "Clinical correlation advised.",
                Status = RadiologyReportStatus.Approved,
                DraftedAtUtc = nowUtc.AddDays(-2).AddHours(1),
                DraftedBy = "Dr. Kavita Iyer",
                VerifiedAtUtc = nowUtc.AddDays(-2).AddHours(2),
                VerifiedBy = "Dr. Kavita Iyer",
                ApprovedAtUtc = nowUtc.AddDays(-2).AddHours(2),
                ApprovedBy = "Dr. Kavita Iyer"
            };

            var ro2 = new RadiologyOrder
            {
                HospitalId = hospitalId,
                BranchId = depts["RAD"].BranchId ?? mainBranchId,
                DepartmentId = depts["RAD"].Id,
                PatientId = patients["MRN-1006"].Id,
                DoctorId = doctors["DOC-1004"].Id,
                RadiologyServiceMasterId = radSvcs["RAD-USG"].Id,
                OrderNumber = "RAD-1002",
                AccessionNumber = "ACC-2026-1002",
                Modality = "Ultrasound",
                ProcedureName = "Ultrasound Whole Abdomen",
                Price = 1500m,
                Priority = DiagnosticPriority.Urgent,
                ClinicalIndication = "Right upper quadrant discomfort",
                Status = RadiologyOrderStatus.Scheduled,
                OrderedAtUtc = nowUtc.AddMinutes(-30),
                ScheduledAtUtc = nowUtc.AddHours(2),
                ScheduledBy = "arjun.menon",
                PerformingTechnicianUserId = radTechUser?.Id,
                AssignedRadiologistUserId = radUser?.Id
            };

            dbContext.RadiologyOrders.AddRange(ro1, ro2);
            await dbContext.SaveChangesAsync(ct);
            existingRadOrders[ro1.OrderNumber] = ro1;
            existingRadOrders[ro2.OrderNumber] = ro2;
        }

        return (existingLabOrders, existingRadOrders);
    }

    private static async Task<(Dictionary<string, PharmacySale> Sales, Dictionary<string, PurchaseOrder> PurchaseOrders)>
        EnsurePharmacyAndInventoryAsync(
            HmsDbContext dbContext,
            Guid hospitalId,
            Guid mainBranchId,
            Guid eastBranchId,
            Dictionary<string, Department> depts,
            Dictionary<string, Patient> patients,
            Dictionary<string, Prescription> prescriptions,
            DateTime nowUtc,
            DateOnly today,
            CancellationToken ct)
    {
        var suppliers = await dbContext.Suppliers.Where(s => s.HospitalId == hospitalId).ToDictionaryAsync(s => s.Code, StringComparer.OrdinalIgnoreCase, ct);
        if (suppliers.Count == 0)
        {
            var supList = new Supplier[]
            {
                new() { HospitalId = hospitalId, Code = "SUP-CIPLA", Name = "MedLife Pharma Distributors", ContactPerson = "Rakesh Jain", Phone = "+91-22-4110-9001", Email = "orders@medlifepharma.local", TaxNumber = "27AABCM1234F1Z5", PaymentTerms = "Net 30" },
                new() { HospitalId = hospitalId, Code = "SUP-SURG", Name = "CareSurg Consumables Pvt Ltd", ContactPerson = "Anita Deshpande", Phone = "+91-22-4110-9002", Email = "sales@caresurg.local", TaxNumber = "27AAACC9876G1Z2", PaymentTerms = "Net 45" }
            };
            dbContext.Suppliers.AddRange(supList);
            await dbContext.SaveChangesAsync(ct);
            foreach (var s in supList) suppliers[s.Code] = s;
        }

        // Medicines & Batches (including normal, low stock, expiring-soon, and expired batch alerts)
        var medicines = await dbContext.Medicines.Where(m => m.HospitalId == hospitalId).ToDictionaryAsync(m => m.Code, StringComparer.OrdinalIgnoreCase, ct);
        if (medicines.Count == 0)
        {
            var medSpecs = new (string Code, string Name, string Generic, string Category, string Form, string Strength, int Reorder, decimal Mrp, bool Rx)[]
            {
                ("MED-ATOR20", "Atorvastatin 20mg Tab", "Atorvastatin", "Cardiovascular", "Tablet", "20mg", 50, 14.50m, true),
                ("MED-PARA650", "Paracetamol 650mg Tab", "Paracetamol", "Antipyretic", "Tablet", "650mg", 100, 3.20m, false),
                ("MED-PANT40", "Pantoprazole 40mg Tab", "Pantoprazole", "Gastrointestinal", "Tablet", "40mg", 60, 11.00m, true),
                ("MED-MET500", "Metformin 500mg SR", "Metformin", "Antidiabetic", "Tablet", "500mg", 80, 6.50m, true),
                ("MED-AMOX500", "Amoxicillin 500mg Cap", "Amoxicillin", "Antibiotic", "Capsule", "500mg", 40, 16.00m, true)
            };
            foreach (var ms in medSpecs)
            {
                var med = new Medicine
                {
                    HospitalId = hospitalId,
                    Code = ms.Code,
                    Name = ms.Name,
                    GenericName = ms.Generic,
                    Manufacturer = "MedLife Labs",
                    Category = ms.Category,
                    DosageForm = ms.Form,
                    Strength = ms.Strength,
                    UnitOfMeasure = ms.Form,
                    ReorderLevel = ms.Reorder,
                    DefaultMrp = ms.Mrp,
                    RequiresPrescription = ms.Rx,
                    IsActive = true
                };
                dbContext.Medicines.Add(med);
                medicines[ms.Code] = med;
            }
            await dbContext.SaveChangesAsync(ct);

            var bAtor = new MedicineBatch { HospitalId = hospitalId, BranchId = mainBranchId, MedicineId = medicines["MED-ATOR20"].Id, SupplierId = suppliers["SUP-CIPLA"].Id, BatchNumber = "AT26-A1", ManufacturedDate = today.AddMonths(-4), ExpiryDate = today.AddMonths(18), InitialQuantity = 300, AvailableQuantity = 270, PurchasePrice = 9.00m, SellingPrice = 14.50m };
            var bPara = new MedicineBatch { HospitalId = hospitalId, BranchId = mainBranchId, MedicineId = medicines["MED-PARA650"].Id, SupplierId = suppliers["SUP-CIPLA"].Id, BatchNumber = "PR26-B1", ManufacturedDate = today.AddMonths(-3), ExpiryDate = today.AddMonths(20), InitialQuantity = 500, AvailableQuantity = 490, PurchasePrice = 1.80m, SellingPrice = 3.20m };
            var bPant = new MedicineBatch { HospitalId = hospitalId, BranchId = mainBranchId, MedicineId = medicines["MED-PANT40"].Id, SupplierId = suppliers["SUP-CIPLA"].Id, BatchNumber = "PN26-C1", ManufacturedDate = today.AddMonths(-6), ExpiryDate = today.AddDays(18), InitialQuantity = 200, AvailableQuantity = 185, PurchasePrice = 6.50m, SellingPrice = 11.00m }; // Expiring soon alert
            var bMet = new MedicineBatch { HospitalId = hospitalId, BranchId = mainBranchId, MedicineId = medicines["MED-MET500"].Id, SupplierId = suppliers["SUP-CIPLA"].Id, BatchNumber = "MT26-D1", ManufacturedDate = today.AddMonths(-5), ExpiryDate = today.AddMonths(14), InitialQuantity = 120, AvailableQuantity = 25, PurchasePrice = 4.00m, SellingPrice = 6.50m }; // Low stock below reorder 80
            var bAmoxExp = new MedicineBatch { HospitalId = hospitalId, BranchId = mainBranchId, MedicineId = medicines["MED-AMOX500"].Id, SupplierId = suppliers["SUP-CIPLA"].Id, BatchNumber = "AM24-EXP", ManufacturedDate = today.AddYears(-2), ExpiryDate = today.AddDays(-10), InitialQuantity = 50, AvailableQuantity = 15, PurchasePrice = 10.00m, SellingPrice = 16.00m }; // Expired lot

            dbContext.MedicineBatches.AddRange(bAtor, bPara, bPant, bMet, bAmoxExp);
            await dbContext.SaveChangesAsync(ct);

            dbContext.PharmacyStockLedgers.AddRange(
                new PharmacyStockLedger { HospitalId = hospitalId, BranchId = mainBranchId, MedicineId = medicines["MED-ATOR20"].Id, MedicineBatchId = bAtor.Id, MovementType = PharmacyLedgerType.BatchReceipt, QuantityDelta = 300, BalanceAfter = 300, ReferenceNumber = "INIT-BAT-1", PerformedBy = "rohan.kulkarni" },
                new PharmacyStockLedger { HospitalId = hospitalId, BranchId = mainBranchId, MedicineId = medicines["MED-PARA650"].Id, MedicineBatchId = bPara.Id, MovementType = PharmacyLedgerType.BatchReceipt, QuantityDelta = 500, BalanceAfter = 500, ReferenceNumber = "INIT-BAT-2", PerformedBy = "rohan.kulkarni" }
            );
            await dbContext.SaveChangesAsync(ct);

            // Dispense Sale for RX-1001 + OTC Sale
            var rx1 = prescriptions["RX-1001"];
            var sale1 = new PharmacySale
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                SaleNumber = "RXS-1001",
                SaleType = PharmacySaleType.PrescriptionDispense,
                PatientId = patients["MRN-1001"].Id,
                PrescriptionId = rx1.Id,
                CustomerName = patients["MRN-1001"].FullName,
                TotalAmount = 600.00m,
                DiscountAmount = 0m,
                NetAmount = 600.00m,
                AllocationStrategy = StockAllocationStrategy.FEFO,
                Status = PharmacySaleStatus.Completed,
                DispensedAtUtc = nowUtc.AddDays(-2),
                DispensedBy = "Rohan Kulkarni",
                Notes = "Prescription RX-1001 full dispense"
            };
            sale1.Items.Add(new PharmacySaleItem { MedicineId = medicines["MED-ATOR20"].Id, MedicineBatchId = bAtor.Id, MedicineName = "Atorvastatin 20mg Tab", BatchNumber = bAtor.BatchNumber, ExpiryDate = bAtor.ExpiryDate, Quantity = 30, UnitPrice = 14.50m, LineTotal = 435.00m });
            sale1.Items.Add(new PharmacySaleItem { MedicineId = medicines["MED-PANT40"].Id, MedicineBatchId = bPant.Id, MedicineName = "Pantoprazole 40mg Tab", BatchNumber = bPant.BatchNumber, ExpiryDate = bPant.ExpiryDate, Quantity = 15, UnitPrice = 11.00m, LineTotal = 165.00m });

            var sale2 = new PharmacySale
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                SaleNumber = "RXS-1002",
                SaleType = PharmacySaleType.OtcSale,
                PatientId = patients["MRN-1002"].Id,
                CustomerName = patients["MRN-1002"].FullName,
                TotalAmount = 32.00m,
                DiscountAmount = 0m,
                NetAmount = 32.00m,
                AllocationStrategy = StockAllocationStrategy.FEFO,
                Status = PharmacySaleStatus.Completed,
                DispensedAtUtc = nowUtc.AddHours(-1),
                DispensedBy = "Rohan Kulkarni",
                Notes = "OTC Paracetamol strip"
            };
            sale2.Items.Add(new PharmacySaleItem { MedicineId = medicines["MED-PARA650"].Id, MedicineBatchId = bPara.Id, MedicineName = "Paracetamol 650mg Tab", BatchNumber = bPara.BatchNumber, ExpiryDate = bPara.ExpiryDate, Quantity = 10, UnitPrice = 3.20m, LineTotal = 32.00m });

            dbContext.PharmacySales.AddRange(sale1, sale2);
            await dbContext.SaveChangesAsync(ct);
        }

        var existingSales = await dbContext.PharmacySales.Where(s => s.HospitalId == hospitalId).ToDictionaryAsync(s => s.SaleNumber, StringComparer.OrdinalIgnoreCase, ct);

        // General Inventory & Procurement
        var existingPos = await dbContext.PurchaseOrders.Where(p => p.HospitalId == hospitalId).ToDictionaryAsync(p => p.OrderNumber, StringComparer.OrdinalIgnoreCase, ct);
        if (!await dbContext.InventoryItems.AnyAsync(i => i.HospitalId == hospitalId, ct))
        {
            var inv1 = new InventoryItem { HospitalId = hospitalId, Code = "INV-GLV-M", Name = "Nitrile Examination Gloves (Box of 100)", Category = "Personal Protective Equipment", UnitOfMeasure = "Box", ReorderLevel = 30, StandardCost = 420m };
            var inv2 = new InventoryItem { HospitalId = hospitalId, Code = "INV-SYR-5", Name = "Sterile Disposable Syringe 5ml", Category = "Medical Disposables", UnitOfMeasure = "Pack of 50", ReorderLevel = 25, StandardCost = 310m };
            var inv3 = new InventoryItem { HospitalId = hospitalId, Code = "INV-CAN-20", Name = "IV Cannula 20G Safety", Category = "Surgical Consumables", UnitOfMeasure = "Box of 50", ReorderLevel = 20, StandardCost = 1150m };
            dbContext.InventoryItems.AddRange(inv1, inv2, inv3);
            await dbContext.SaveChangesAsync(ct);

            dbContext.InventoryStockBalances.AddRange(
                new InventoryStockBalance { HospitalId = hospitalId, BranchId = mainBranchId, InventoryItemId = inv1.Id, QuantityOnHand = 85 },
                new InventoryStockBalance { HospitalId = hospitalId, BranchId = mainBranchId, InventoryItemId = inv2.Id, QuantityOnHand = 12 }, // Low stock alert
                new InventoryStockBalance { HospitalId = hospitalId, BranchId = eastBranchId, InventoryItemId = inv3.Id, QuantityOnHand = 40 }
            );

            var req1 = new StockRequisition
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                DepartmentId = depts["ICU"].Id,
                RequisitionNumber = "REQ-1001",
                Status = RequisitionStatus.Submitted,
                RequestedAtUtc = nowUtc.AddHours(-3),
                RequestedBy = "sunita.fernandes",
                Notes = "Weekly ICU sterile consumables replenishment"
            };
            req1.Items.Add(new StockRequisitionItem { InventoryItemId = inv1.Id, RequestedQuantity = 10 });
            req1.Items.Add(new StockRequisitionItem { InventoryItemId = inv2.Id, RequestedQuantity = 5 });
            dbContext.StockRequisitions.Add(req1);

            var po1 = new PurchaseOrder
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                SupplierId = suppliers["SUP-SURG"].Id,
                OrderNumber = "PO-1001",
                Status = PurchaseOrderStatus.Received,
                OrderDateUtc = nowUtc.AddDays(-5),
                ExpectedDeliveryDate = today.AddDays(-2),
                TotalAmount = 33600m,
                ApprovedAtUtc = nowUtc.AddDays(-5),
                ApprovedBy = "inventory_manager",
                Notes = "Received in full via GRN-1001"
            };
            var poItem1 = new PurchaseOrderItem { InventoryItemId = inv1.Id, OrderedQuantity = 80, ReceivedQuantity = 80, UnitCost = 420m, LineTotal = 33600m };
            po1.Items.Add(poItem1);

            var po2 = new PurchaseOrder
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                SupplierId = suppliers["SUP-SURG"].Id,
                OrderNumber = "PO-1002",
                Status = PurchaseOrderStatus.Approved,
                OrderDateUtc = nowUtc.AddHours(-6),
                ExpectedDeliveryDate = today.AddDays(3),
                TotalAmount = 15500m,
                ApprovedAtUtc = nowUtc.AddHours(-5),
                ApprovedBy = "inventory_manager",
                Notes = "Pending supplier delivery"
            };
            po2.Items.Add(new PurchaseOrderItem { InventoryItemId = inv2.Id, OrderedQuantity = 50, ReceivedQuantity = 0, UnitCost = 310m, LineTotal = 15500m });

            dbContext.PurchaseOrders.AddRange(po1, po2);
            await dbContext.SaveChangesAsync(ct);

            var grn1 = new GoodsReceiptNote
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                PurchaseOrderId = po1.Id,
                SupplierId = suppliers["SUP-SURG"].Id,
                GrnNumber = "GRN-1001",
                SupplierInvoiceNumber = "CS-88412",
                ReceivedAtUtc = nowUtc.AddDays(-2),
                ReceivedBy = "storekeeper",
                Notes = "Inspected and stocked at Central Store"
            };
            grn1.Items.Add(new GoodsReceiptItem { PurchaseOrderItemId = poItem1.Id, InventoryItemId = inv1.Id, ReceivedQuantity = 80, UnitCost = 420m, LotNumber = "LOT-GLV-26" });
            dbContext.GoodsReceiptNotes.Add(grn1);

            dbContext.StockMovementLedgers.Add(new StockMovementLedger
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                InventoryItemId = inv1.Id,
                MovementType = StockMovementType.GoodsReceipt,
                QuantityDelta = 80,
                BalanceAfter = 85,
                ReferenceNumber = "GRN-1001",
                Notes = "Received against PO-1001",
                OccurredAtUtc = nowUtc.AddDays(-2),
                PerformedBy = "storekeeper"
            });

            await dbContext.SaveChangesAsync(ct);
            existingPos[po1.OrderNumber] = po1;
            existingPos[po2.OrderNumber] = po2;
        }

        return (existingSales, existingPos);
    }

    private static async Task<Dictionary<string, Invoice>> EnsureBillingInsuranceAndAccountsAsync(
        HmsDbContext dbContext,
        Guid hospitalId,
        Guid mainBranchId,
        Dictionary<string, Patient> patients,
        Dictionary<string, Admission> admissions,
        Dictionary<string, LabOrder> labOrders,
        Dictionary<string, RadiologyOrder> radOrders,
        Dictionary<string, PharmacySale> sales,
        DateTime nowUtc,
        DateOnly today,
        CancellationToken ct)
    {
        // Taxes & Billing Packages
        if (!await dbContext.TaxConfigurations.AnyAsync(t => t.HospitalId == hospitalId, ct))
        {
            var t0 = new TaxConfiguration { HospitalId = hospitalId, Code = "GST0", Name = "Healthcare Clinical Services (0% GST Exempt)", RatePercentage = 0m, AppliesToCategory = InvoiceCategory.OPD, IsDefault = true };
            var t5 = new TaxConfiguration { HospitalId = hospitalId, Code = "GST5", Name = "Pharmaceutical GST 5%", RatePercentage = 5m, AppliesToCategory = InvoiceCategory.Pharmacy };
            var t12 = new TaxConfiguration { HospitalId = hospitalId, Code = "GST12", Name = "Diagnostic Devices & Kits 12%", RatePercentage = 12m, AppliesToCategory = InvoiceCategory.Package };
            dbContext.TaxConfigurations.AddRange(t0, t5, t12);
            await dbContext.SaveChangesAsync(ct);

            var pkg = new BillingPackage
            {
                HospitalId = hospitalId,
                Code = "PKG-CARD-EXEC",
                Name = "Executive Cardiac Wellness Package",
                Category = InvoiceCategory.Package,
                PackagePrice = 3500m,
                TaxConfigurationId = t0.Id,
                Description = "Includes Cardiologist Consultation, Chest X-Ray & Metabolic Lab Panel."
            };
            pkg.Items.Add(new BillingPackageItem { ServiceCode = "CON-CARD", Description = "Senior Cardiologist Consultation", DefaultQuantity = 1, AllocatedAmount = 1200m });
            pkg.Items.Add(new BillingPackageItem { ServiceCode = "RAD-CXR", Description = "Chest X-Ray PA View", DefaultQuantity = 1, AllocatedAmount = 600m });
            pkg.Items.Add(new BillingPackageItem { ServiceCode = "PROF-MET", Description = "Cardiac & Metabolic Blood Panel", DefaultQuantity = 1, AllocatedAmount = 1700m });
            dbContext.BillingPackages.Add(pkg);
            await dbContext.SaveChangesAsync(ct);
        }

        // Insurance Providers & Policies
        var providers = await dbContext.InsuranceProviders.Where(p => p.HospitalId == hospitalId).ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, ct);
        if (providers.Count == 0)
        {
            var star = new InsuranceProvider { HospitalId = hospitalId, Code = "INS-STAR", Name = "Star Health & Allied Insurance", ProviderType = "Insurance Carrier", ContactPerson = "Desk Support", Phone = "+91-1800-102-4477", Email = "claims@starhealth.local", PolicyTerms = "Cashless pre-auth within 24h of IPD admission." };
            var medi = new InsuranceProvider { HospitalId = hospitalId, Code = "TPA-MEDI", Name = "MediAssist India TPA", ProviderType = "Third-Party Administrator (TPA)", ContactPerson = "PreAuth Desk", Phone = "+91-1800-425-9449", Email = "tpa@mediassist.local", PolicyTerms = "Standard corporate cashless network." };
            dbContext.InsuranceProviders.AddRange(star, medi);
            await dbContext.SaveChangesAsync(ct);
            providers[star.Code] = star;
            providers[medi.Code] = medi;
        }

        var policies = await dbContext.PatientInsurancePolicies.Where(p => p.HospitalId == hospitalId).ToDictionaryAsync(p => p.PolicyNumber, StringComparer.OrdinalIgnoreCase, ct);
        if (policies.Count == 0)
        {
            var pol1 = new PatientInsurancePolicy
            {
                HospitalId = hospitalId,
                PatientId = patients["MRN-1001"].Id,
                InsuranceProviderId = providers["INS-STAR"].Id,
                PolicyNumber = "SH-2026-99011",
                GroupNumber = "GRP-FAM-01",
                MemberId = "MEM-AA-1001",
                CoverageLimit = 500000m,
                CopayPercentage = 10m,
                ValidFrom = today.AddMonths(-6),
                ValidTo = today.AddMonths(6),
                IsVerified = true,
                VerifiedAtUtc = nowUtc.AddDays(-5),
                VerifiedBy = "insurance_coordinator"
            };
            var pol2 = new PatientInsurancePolicy
            {
                HospitalId = hospitalId,
                PatientId = patients["MRN-1005"].Id,
                InsuranceProviderId = providers["TPA-MEDI"].Id,
                PolicyNumber = "MA-2026-77402",
                GroupNumber = "CORP-TECH",
                MemberId = "MEM-KR-1005",
                CoverageLimit = 800000m,
                CopayPercentage = 0m,
                ValidFrom = today.AddMonths(-3),
                ValidTo = today.AddMonths(9),
                IsVerified = true,
                VerifiedAtUtc = nowUtc.AddDays(-2),
                VerifiedBy = "insurance_coordinator"
            };
            dbContext.PatientInsurancePolicies.AddRange(pol1, pol2);
            await dbContext.SaveChangesAsync(ct);
            policies[pol1.PolicyNumber] = pol1;
            policies[pol2.PolicyNumber] = pol2;
        }

        // Standard 9-account General Ledger Chart of Accounts
        var chart = await dbContext.Accounts.Where(a => a.HospitalId == hospitalId).ToDictionaryAsync(a => a.Code, StringComparer.OrdinalIgnoreCase, ct);
        if (chart.Count == 0)
        {
            var defaultChart = new (string Code, string Name, AccountType Type)[]
            {
                ("1000", "Cash on Hand", AccountType.Asset),
                ("1010", "Bank & Digital Clearing", AccountType.Asset),
                ("1100", "Patient Accounts Receivable", AccountType.Asset),
                ("1120", "Insurance & TPA Receivable", AccountType.Asset),
                ("2100", "Patient Advance Deposits", AccountType.Liability),
                ("2200", "Taxes & GST Payable", AccountType.Liability),
                ("3000", "Hospital Capital & Retained Earnings", AccountType.Equity),
                ("4000", "Hospital Operating Revenue", AccountType.Revenue),
                ("5000", "Patient Refunds & Allowances", AccountType.Expense)
            };
            foreach (var c in defaultChart)
            {
                var acct = new Account { HospitalId = hospitalId, Code = c.Code, Name = c.Name, AccountType = c.Type, IsSystemAccount = true, IsActive = true };
                dbContext.Accounts.Add(acct);
                chart[c.Code] = acct;
            }
            await dbContext.SaveChangesAsync(ct);
        }

        // Invoices, Deposits, Payments, Insurance Claims & Balanced GL Journals
        var invoices = await dbContext.Invoices.Where(i => i.HospitalId == hospitalId).ToDictionaryAsync(i => i.InvoiceNumber, StringComparer.OrdinalIgnoreCase, ct);
        if (invoices.Count == 0)
        {
            // Paid Invoice for Aarav Sharma (Patient Portal shows Paid!)
            var inv1 = new Invoice
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                InvoiceNumber = "INV-1001",
                Category = InvoiceCategory.OPD,
                PatientId = patients["MRN-1001"].Id,
                LabOrderId = labOrders["LAB-1001"].Id,
                RadiologyOrderId = radOrders["RAD-1001"].Id,
                PharmacySaleId = sales["RXS-1001"].Id,
                Status = InvoiceStatus.Paid,
                InvoiceDateUtc = nowUtc.AddDays(-2),
                DueDateUtc = nowUtc.AddDays(5),
                SubTotal = 2850m,
                DiscountAmount = 0m,
                TaxAmount = 0m,
                TotalAmount = 2850m,
                PaidAmount = 2850m,
                BalanceDue = 0m,
                ApprovedAtUtc = nowUtc.AddDays(-2),
                ApprovedBy = "billing_executive"
            };
            inv1.Items.Add(new InvoiceItem { ServiceType = "Consultation", ServiceCode = "DOC-1001", Description = "Cardiology Consultation (Dr. Vikram Mehta)", Quantity = 1m, UnitPrice = 1200m, LineTotal = 1200m });
            inv1.Items.Add(new InvoiceItem { ServiceType = "Laboratory", ServiceCode = "LAB-CHOL", Description = "Total Cholesterol Assay", Quantity = 1m, UnitPrice = 450m, LineTotal = 450m });
            inv1.Items.Add(new InvoiceItem { ServiceType = "Radiology", ServiceCode = "RAD-CXR", Description = "Chest X-Ray (PA View)", Quantity = 1m, UnitPrice = 600m, LineTotal = 600m });
            inv1.Items.Add(new InvoiceItem { ServiceType = "Pharmacy", ServiceCode = "RXS-1001", Description = "Dispensed Prescription RX-1001", Quantity = 1m, UnitPrice = 600m, LineTotal = 600m });

            // PartiallyPaid IPD Invoice for Karthik Reddy
            var inv2 = new Invoice
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                InvoiceNumber = "INV-1002",
                Category = InvoiceCategory.IPD,
                PatientId = patients["MRN-1005"].Id,
                AdmissionId = admissions["ADM-1002"].Id,
                Status = InvoiceStatus.PartiallyPaid,
                InvoiceDateUtc = nowUtc.AddHours(-8),
                DueDateUtc = nowUtc.AddDays(7),
                SubTotal = 45000m,
                DiscountAmount = 0m,
                TaxAmount = 0m,
                TotalAmount = 45000m,
                PaidAmount = 15000m,
                BalanceDue = 30000m,
                ApprovedAtUtc = nowUtc.AddHours(-8),
                ApprovedBy = "billing_executive"
            };
            inv2.Items.Add(new InvoiceItem { ServiceType = "InpatientPackage", ServiceCode = "SURG-CHOL", Description = "Laparoscopic Cholecystectomy & Suite Stay (2 Days)", Quantity = 1m, UnitPrice = 45000m, LineTotal = 45000m });

            // Draft Invoice pending review
            var inv3 = new Invoice
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                InvoiceNumber = "INV-1003",
                Category = InvoiceCategory.OPD,
                PatientId = patients["MRN-1002"].Id,
                Status = InvoiceStatus.Draft,
                InvoiceDateUtc = nowUtc.AddMinutes(-30),
                SubTotal = 1000m,
                TotalAmount = 1000m,
                BalanceDue = 1000m
            };
            inv3.Items.Add(new InvoiceItem { ServiceType = "Consultation", ServiceCode = "DOC-1002", Description = "General Medicine Consultation", Quantity = 1m, UnitPrice = 750m, LineTotal = 750m });
            inv3.Items.Add(new InvoiceItem { ServiceType = "Laboratory", ServiceCode = "LAB-HB", Description = "Hemoglobin (Hb)", Quantity = 1m, UnitPrice = 250m, LineTotal = 250m });

            dbContext.Invoices.AddRange(inv1, inv2, inv3);
            await dbContext.SaveChangesAsync(ct);

            var dep1 = new PatientDeposit
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                PatientId = patients["MRN-1004"].Id,
                AdmissionId = admissions["ADM-1001"].Id,
                DepositNumber = "DEP-1001",
                InitialAmount = 25000m,
                RemainingBalance = 25000m,
                PaymentMethod = PaymentMethod.Card,
                ReferenceNumber = "TXN-CARD-99104",
                ReceivedAtUtc = nowUtc.AddHours(-15),
                ReceivedBy = "cashier",
                Notes = "ICU Emergency admission security deposit"
            };
            dbContext.PatientDeposits.Add(dep1);
            await dbContext.SaveChangesAsync(ct);

            dbContext.PaymentTransactions.AddRange(
                new PaymentTransaction { HospitalId = hospitalId, BranchId = mainBranchId, InvoiceId = inv1.Id, PatientId = inv1.PatientId, ReceiptNumber = "RCP-1001", TransactionType = PaymentTransactionType.Payment, PaymentMethod = PaymentMethod.UPI, Amount = 2850m, TransactionDateUtc = nowUtc.AddDays(-2).AddHours(5), ReferenceNumber = "UPI-661209112", ProcessedBy = "cashier", Notes = "Settled at OPD counter" },
                new PaymentTransaction { HospitalId = hospitalId, BranchId = mainBranchId, InvoiceId = inv2.Id, PatientId = inv2.PatientId, ReceiptNumber = "RCP-1002", TransactionType = PaymentTransactionType.Payment, PaymentMethod = PaymentMethod.Card, Amount = 15000m, TransactionDateUtc = nowUtc.AddHours(-7), ReferenceNumber = "CARD-4490122", ProcessedBy = "cashier", Notes = "Partial self-pay; balance under TPA pre-auth" },
                new PaymentTransaction { HospitalId = hospitalId, BranchId = mainBranchId, PatientDepositId = dep1.Id, PatientId = dep1.PatientId, ReceiptNumber = "RCP-1003", TransactionType = PaymentTransactionType.AdvanceDeposit, PaymentMethod = PaymentMethod.Card, Amount = 25000m, TransactionDateUtc = dep1.ReceivedAtUtc, ReferenceNumber = dep1.ReferenceNumber, ProcessedBy = "cashier", Notes = "ICU Advance Deposit" }
            );

            dbContext.InsuranceClaims.AddRange(
                new InsuranceClaim
                {
                    HospitalId = hospitalId,
                    BranchId = mainBranchId,
                    ClaimNumber = "CLM-1001",
                    PatientId = patients["MRN-1005"].Id,
                    PatientInsurancePolicyId = policies["MA-2026-77402"].Id,
                    InvoiceId = inv2.Id,
                    AdmissionId = admissions["ADM-1002"].Id,
                    Status = InsuranceClaimStatus.PreAuthApproved,
                    RequestedAmount = 30000m,
                    ApprovedAmount = 30000m,
                    PreAuthCode = "PA-MEDI-2026-881",
                    SubmittedAtUtc = nowUtc.AddDays(-2),
                    ApprovedAtUtc = nowUtc.AddDays(-1),
                    ApprovedBy = "claims_manager",
                    Notes = "Pre-authorized for surgical balance due."
                },
                new InsuranceClaim
                {
                    HospitalId = hospitalId,
                    BranchId = mainBranchId,
                    ClaimNumber = "CLM-1002",
                    PatientId = patients["MRN-1001"].Id,
                    PatientInsurancePolicyId = policies["SH-2026-99011"].Id,
                    Status = InsuranceClaimStatus.Settled,
                    RequestedAmount = 12000m,
                    ApprovedAmount = 10800m,
                    SettledAmount = 10800m,
                    PreAuthCode = "PA-STAR-2026-114",
                    SubmittedAtUtc = nowUtc.AddDays(-9),
                    ApprovedAtUtc = nowUtc.AddDays(-7),
                    ApprovedBy = "claims_manager",
                    SettledAtUtc = nowUtc.AddDays(-5),
                    Notes = "Prior outpatient procedure settled after 10% copay."
                }
            );

            // Balanced Double-Entry Journals matching Invoices, Receipts, Deposit, and Settled Claim
            var je1 = new JournalEntry { HospitalId = hospitalId, BranchId = mainBranchId, JournalNumber = "JRN-1001", EntryDateUtc = nowUtc.AddDays(-2), ReferenceType = "Invoice", ReferenceId = inv1.Id, ReferenceNumber = inv1.InvoiceNumber, Description = "OPD/Diagnostic Revenue Recognition INV-1001", Status = JournalEntryStatus.Posted, TotalDebit = 2850m, TotalCredit = 2850m, PostedAtUtc = nowUtc.AddDays(-2), PostedBy = "accountant" };
            je1.Lines.Add(new JournalEntryLine { AccountId = chart["1100"].Id, DebitAmount = 2850m, CreditAmount = 0m, Description = "Patient AR INV-1001" });
            je1.Lines.Add(new JournalEntryLine { AccountId = chart["4000"].Id, DebitAmount = 0m, CreditAmount = 2850m, Description = "Operating Revenue INV-1001" });

            var je2 = new JournalEntry { HospitalId = hospitalId, BranchId = mainBranchId, JournalNumber = "JRN-1002", EntryDateUtc = nowUtc.AddDays(-2), ReferenceType = "Payment", ReferenceNumber = "RCP-1001", Description = "UPI Collection INV-1001", Status = JournalEntryStatus.Posted, TotalDebit = 2850m, TotalCredit = 2850m, PostedAtUtc = nowUtc.AddDays(-2), PostedBy = "accountant" };
            je2.Lines.Add(new JournalEntryLine { AccountId = chart["1010"].Id, DebitAmount = 2850m, CreditAmount = 0m, Description = "Digital Clearing UPI" });
            je2.Lines.Add(new JournalEntryLine { AccountId = chart["1100"].Id, DebitAmount = 0m, CreditAmount = 2850m, Description = "AR Settlement INV-1001" });

            var je3 = new JournalEntry { HospitalId = hospitalId, BranchId = mainBranchId, JournalNumber = "JRN-1003", EntryDateUtc = nowUtc.AddHours(-8), ReferenceType = "Invoice", ReferenceId = inv2.Id, ReferenceNumber = inv2.InvoiceNumber, Description = "IPD Revenue & Partial Payment INV-1002", Status = JournalEntryStatus.Posted, TotalDebit = 60000m, TotalCredit = 60000m, PostedAtUtc = nowUtc.AddHours(-7), PostedBy = "accountant" };
            je3.Lines.Add(new JournalEntryLine { AccountId = chart["1100"].Id, DebitAmount = 45000m, CreditAmount = 0m, Description = "IPD Patient AR INV-1002" });
            je3.Lines.Add(new JournalEntryLine { AccountId = chart["4000"].Id, DebitAmount = 0m, CreditAmount = 45000m, Description = "Surgical Package Revenue INV-1002" });
            je3.Lines.Add(new JournalEntryLine { AccountId = chart["1010"].Id, DebitAmount = 15000m, CreditAmount = 0m, Description = "Card Deposit RCP-1002" });
            je3.Lines.Add(new JournalEntryLine { AccountId = chart["1100"].Id, DebitAmount = 0m, CreditAmount = 15000m, Description = "Partial AR Clearing INV-1002" });

            var je4 = new JournalEntry { HospitalId = hospitalId, BranchId = mainBranchId, JournalNumber = "JRN-1004", EntryDateUtc = nowUtc.AddHours(-15), ReferenceType = "Deposit", ReferenceId = dep1.Id, ReferenceNumber = dep1.DepositNumber, Description = "Patient Security Deposit DEP-1001", Status = JournalEntryStatus.Posted, TotalDebit = 25000m, TotalCredit = 25000m, PostedAtUtc = nowUtc.AddHours(-15), PostedBy = "accountant" };
            je4.Lines.Add(new JournalEntryLine { AccountId = chart["1010"].Id, DebitAmount = 25000m, CreditAmount = 0m, Description = "Card Clearing DEP-1001" });
            je4.Lines.Add(new JournalEntryLine { AccountId = chart["2100"].Id, DebitAmount = 0m, CreditAmount = 25000m, Description = "Patient Advance Deposit Liability" });

            dbContext.JournalEntries.AddRange(je1, je2, je3, je4);
            await dbContext.SaveChangesAsync(ct);

            invoices[inv1.InvoiceNumber] = inv1;
            invoices[inv2.InvoiceNumber] = inv2;
            invoices[inv3.InvoiceNumber] = inv3;
        }

        return invoices;
    }

    private static async Task EnsurePhase9OperationsAsync(
        HmsDbContext dbContext,
        Guid hospitalId,
        Guid mainBranchId,
        Guid eastBranchId,
        Dictionary<string, Department> depts,
        Dictionary<string, Doctor> doctors,
        Dictionary<string, StaffMember> staff,
        Dictionary<string, Patient> patients,
        Dictionary<string, Admission> admissions,
        Dictionary<string, Appointment> appointments,
        Dictionary<string, Invoice> invoices,
        DateTime nowUtc,
        DateOnly today,
        CancellationToken ct)
    {
        // 1. Operation Theatre & Surgery Schedules
        if (!await dbContext.OperatingTheatres.AnyAsync(o => o.HospitalId == hospitalId, ct))
        {
            var ot1 = new OperatingTheatre { HospitalId = hospitalId, BranchId = mainBranchId, Code = "OT-01", Name = "Modular Surgical Suite 1", TheatreType = "General & Laparoscopic Surgery", Status = OperatingTheatreStatus.Available };
            var ot2 = new OperatingTheatre { HospitalId = hospitalId, BranchId = mainBranchId, Code = "OT-02", Name = "Cardiac & Hybrid OT 2", TheatreType = "Cardiothoracic Surgery", Status = OperatingTheatreStatus.Available };
            dbContext.OperatingTheatres.AddRange(ot1, ot2);
            await dbContext.SaveChangesAsync(ct);

            dbContext.SurgerySchedules.AddRange(
                new SurgerySchedule
                {
                    HospitalId = hospitalId,
                    BranchId = mainBranchId,
                    OperatingTheatreId = ot1.Id,
                    PatientId = patients["MRN-1005"].Id,
                    AdmissionId = admissions["ADM-1002"].Id,
                    LeadSurgeonDoctorId = doctors["DOC-1003"].Id,
                    AnesthetistDoctorId = doctors["DOC-1005"].Id,
                    SurgeryNumber = "SRG-1001",
                    ProcedureName = "Laparoscopic Cholecystectomy",
                    ScheduledStartUtc = nowUtc.AddDays(-2).AddHours(2),
                    ScheduledEndUtc = nowUtc.AddDays(-2).AddHours(4),
                    Priority = "Elective",
                    Status = SurgeryStatus.Completed,
                    PreOpChecklistCompleted = true,
                    ConsentSigned = true,
                    AnesthesiaType = "General Anesthesia",
                    AnesthesiaNotes = "Uneventful induction & extubation.",
                    OperativeFindings = "Inflamed gallbladder with multiple small calculi; cystic duct clipped safely.",
                    PostOpInstructions = "Monitor port sites; clear liquids after 6 hours.",
                    ActualStartUtc = nowUtc.AddDays(-2).AddHours(2),
                    ActualEndUtc = nowUtc.AddDays(-2).AddHours(3).AddMinutes(40)
                },
                new SurgerySchedule
                {
                    HospitalId = hospitalId,
                    BranchId = mainBranchId,
                    OperatingTheatreId = ot1.Id,
                    PatientId = patients["MRN-1007"].Id,
                    LeadSurgeonDoctorId = doctors["DOC-1003"].Id,
                    SurgeryNumber = "SRG-1002",
                    ProcedureName = "Right Inguinal Hernioplasty",
                    ScheduledStartUtc = nowUtc.AddDays(1).AddHours(3),
                    ScheduledEndUtc = nowUtc.AddDays(1).AddHours(5),
                    Priority = "Elective",
                    Status = SurgeryStatus.PreOpChecklistDone,
                    PreOpChecklistCompleted = true,
                    ConsentSigned = true,
                    AnesthesiaType = "Spinal Anesthesia",
                    Notes = "Pre-op anesthesia fitness cleared."
                }
            );
            await dbContext.SaveChangesAsync(ct);
        }

        // 2. Blood Bank: Donors, Bags & Cross-Matched Transfusion
        if (!await dbContext.BloodDonors.AnyAsync(b => b.HospitalId == hospitalId, ct))
        {
            var d1 = new BloodDonor { HospitalId = hospitalId, DonorNumber = "DON-1001", FullName = "Sandeep Kulkarni", BloodGroup = "O+", DateOfBirth = new DateOnly(1992, 5, 11), Gender = "Male", Phone = "+91-98330-55001", Email = "sandeep.donor@hms.local", LastDonationDate = today.AddDays(-15), IsEligible = true };
            var d2 = new BloodDonor { HospitalId = hospitalId, DonorNumber = "DON-1002", FullName = "Pooja Deshmukh", BloodGroup = "AB+", DateOfBirth = new DateOnly(1995, 9, 4), Gender = "Female", Phone = "+91-98330-55002", LastDonationDate = today.AddDays(-10), IsEligible = true };
            dbContext.BloodDonors.AddRange(d1, d2);
            await dbContext.SaveChangesAsync(ct);

            var bag1 = new BloodBagInventory { HospitalId = hospitalId, BranchId = mainBranchId, BloodDonorId = d1.Id, BagNumber = "BAG-1001", BloodGroup = "O+", ComponentType = "Packed Red Blood Cells (PRBC)", VolumeMl = 350, CollectedAtUtc = nowUtc.AddDays(-15), ExpiryDate = today.AddDays(25), ScreeningStatus = BloodScreeningStatus.SafeCleared, Status = BloodBagStatus.Available };
            var bag2 = new BloodBagInventory { HospitalId = hospitalId, BranchId = mainBranchId, BloodDonorId = d2.Id, BagNumber = "BAG-1002", BloodGroup = "AB+", ComponentType = "Packed Red Blood Cells (PRBC)", VolumeMl = 350, CollectedAtUtc = nowUtc.AddDays(-10), ExpiryDate = today.AddDays(30), ScreeningStatus = BloodScreeningStatus.SafeCleared, Status = BloodBagStatus.Issued };
            var bag3 = new BloodBagInventory { HospitalId = hospitalId, BranchId = mainBranchId, BagNumber = "BAG-1003", BloodGroup = "A-", ComponentType = "Fresh Frozen Plasma (FFP)", VolumeMl = 250, CollectedAtUtc = nowUtc.AddDays(-2), ExpiryDate = today.AddMonths(11), ScreeningStatus = BloodScreeningStatus.Pending, Status = BloodBagStatus.Quarantined };
            dbContext.BloodBagInventories.AddRange(bag1, bag2, bag3);
            await dbContext.SaveChangesAsync(ct);

            dbContext.BloodTransfusionRecords.Add(new BloodTransfusionRecord
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                BloodBagInventoryId = bag2.Id,
                PatientId = patients["MRN-1004"].Id,
                AdmissionId = admissions["ADM-1001"].Id,
                IssueNumber = "ISS-1001",
                CrossMatchStatus = "Compatible",
                CrossMatchVerifiedBy = "blood_bank_officer",
                IssuedAtUtc = nowUtc.AddHours(-12),
                CompletedAtUtc = nowUtc.AddHours(-9),
                TransfusionReactionNotes = "Transfused 1 unit PRBC without adverse reaction."
            });
            await dbContext.SaveChangesAsync(ct);
        }

        // 3. HR Leave Requests & Monthly Payroll Run
        if (!await dbContext.PayrollRuns.AnyAsync(p => p.HospitalId == hospitalId, ct))
        {
            var nurseStaff = staff["STF-1001"];
            var labTechStaff = staff["STF-1004"];
            var pharmStaff = staff["STF-1003"];
            var hrStaff = staff["STF-1007"];

            dbContext.StaffLeaveRequests.AddRange(
                new StaffLeaveRequest { HospitalId = hospitalId, BranchId = mainBranchId, StaffMemberId = nurseStaff.Id, LeaveType = LeaveType.Earned, StartDate = today.AddDays(7), EndDate = today.AddDays(9), DaysCount = 3, Reason = "Family wedding attendance", Status = LeaveRequestStatus.Pending },
                new StaffLeaveRequest { HospitalId = hospitalId, BranchId = mainBranchId, StaffMemberId = labTechStaff.Id, LeaveType = LeaveType.Casual, StartDate = today.AddDays(-4), EndDate = today.AddDays(-4), DaysCount = 1, Reason = "Personal work", Status = LeaveRequestStatus.Approved, DecidedBy = "suresh.iyer", DecidedAtUtc = nowUtc.AddDays(-5), DecisionNotes = "Approved with shift cover." }
            );

            var salaries = new (StaffMember Member, decimal Basic, decimal Hra, decimal Med, decimal Other, decimal Tax, decimal Pf)[]
            {
                (nurseStaff, 32000m, 12800m, 3000m, 2200m, 2500m, 3840m),
                (pharmStaff, 45000m, 18000m, 3000m, 4000m, 5500m, 5400m),
                (labTechStaff, 35000m, 14000m, 3000m, 2000m, 3000m, 4200m),
                (hrStaff, 65000m, 26000m, 5000m, 4000m, 12000m, 7800m)
            };

            var run = new PayrollRun
            {
                HospitalId = hospitalId,
                BranchId = mainBranchId,
                PayrollNumber = "PAY-1001",
                Year = nowUtc.Year,
                Month = nowUtc.Month,
                Status = PayrollRunStatus.Processed,
                ProcessedAtUtc = nowUtc.AddDays(-1),
                ProcessedBy = "nandini.rao"
            };

            decimal totGross = 0m, totDed = 0m, totNet = 0m;
            foreach (var s in salaries)
            {
                var gross = s.Basic + s.Hra + s.Med + s.Other;
                var ded = s.Tax + s.Pf;
                var net = gross - ded;
                totGross += gross;
                totDed += ded;
                totNet += net;

                dbContext.SalaryStructures.Add(new SalaryStructure
                {
                    HospitalId = hospitalId,
                    StaffMemberId = s.Member.Id,
                    BasicSalary = s.Basic,
                    HraAllowance = s.Hra,
                    MedicalAllowance = s.Med,
                    OtherAllowances = s.Other,
                    TaxDeduction = s.Tax,
                    PfDeduction = s.Pf,
                    NetMonthlyPay = net,
                    EffectiveFrom = today.AddMonths(-6),
                    IsActive = true
                });
                run.Payslips.Add(new Payslip
                {
                    StaffMemberId = s.Member.Id,
                    WorkingDays = 30,
                    UnpaidLeaveDays = 0,
                    GrossEarnings = gross,
                    TotalDeductions = ded,
                    NetPay = net
                });
            }

            run.TotalGrossPay = totGross;
            run.TotalDeductions = totDed;
            run.TotalNetPay = totNet;
            dbContext.PayrollRuns.Add(run);
            await dbContext.SaveChangesAsync(ct);
        }

        // 4. Ambulance Fleet, Equipment, Maintenance & Biomedical Waste
        if (!await dbContext.AmbulanceVehicles.AnyAsync(a => a.HospitalId == hospitalId, ct))
        {
            var amb1 = new AmbulanceVehicle { HospitalId = hospitalId, BranchId = mainBranchId, VehicleNumber = "MH-01-EM-1081", VehicleType = "Advanced Life Support (ALS)", DriverName = "Ramesh Yadav", DriverPhone = "+91-98202-22010", Status = AmbulanceStatus.Available, OdometerKm = 42180 };
            var amb2 = new AmbulanceVehicle { HospitalId = hospitalId, BranchId = eastBranchId, VehicleNumber = "MH-01-EM-1082", VehicleType = "Basic Life Support (BLS)", DriverName = "Kiran Pawar", DriverPhone = "+91-98202-22019", Status = AmbulanceStatus.OnTrip, OdometerKm = 31940 };
            dbContext.AmbulanceVehicles.AddRange(amb1, amb2);
            await dbContext.SaveChangesAsync(ct);

            dbContext.AmbulanceTrips.AddRange(
                new AmbulanceTrip { HospitalId = hospitalId, BranchId = mainBranchId, AmbulanceVehicleId = amb1.Id, PatientId = patients["MRN-1004"].Id, TripNumber = "AMB-1001", PickupLocation = "Bandra West, Hill Road", DropLocation = "HMS Emergency Gate 1", EmergencyContact = "+91-98111-10004", RequestedAtUtc = nowUtc.AddHours(-19), DispatchedAtUtc = nowUtc.AddHours(-18).AddMinutes(-55), CompletedAtUtc = nowUtc.AddHours(-18), DistanceKm = 6, Status = AmbulanceTripStatus.Completed, Notes = "Cardiac ALS emergency transport." },
                new AmbulanceTrip { HospitalId = hospitalId, BranchId = eastBranchId, AmbulanceVehicleId = amb2.Id, TripNumber = "AMB-1002", PickupLocation = "Powai Lake Plaza", DropLocation = "HMS East Wing Campus", EmergencyContact = "+91-98200-55011", RequestedAtUtc = nowUtc.AddMinutes(-25), DispatchedAtUtc = nowUtc.AddMinutes(-20), DistanceKm = 11, Status = AmbulanceTripStatus.Dispatched, Notes = "En-route patient pickup." }
            );

            var eq1 = new FacilityEquipment { HospitalId = hospitalId, BranchId = mainBranchId, DepartmentId = depts["ICU"].Id, AssetCode = "EQ-VENT-01", Name = "Mindray SV800 ICU Ventilator", Category = "Critical Care", SerialNumber = "SN-MV-88401", LastServiceDate = today.AddMonths(-2), NextMaintenanceDate = today.AddMonths(4), Status = EquipmentStatus.Operational };
            var eq2 = new FacilityEquipment { HospitalId = hospitalId, BranchId = eastBranchId, DepartmentId = depts["RAD"].Id, AssetCode = "EQ-CT-01", Name = "GE Revolution 64-Slice CT", Category = "Radiology", SerialNumber = "SN-GE-99012", LastServiceDate = today.AddMonths(-5), NextMaintenanceDate = today.AddDays(15), Status = EquipmentStatus.UnderMaintenance };
            dbContext.FacilityEquipments.AddRange(eq1, eq2);
            await dbContext.SaveChangesAsync(ct);

            dbContext.MaintenanceTickets.AddRange(
                new MaintenanceTicket { HospitalId = hospitalId, BranchId = eastBranchId, FacilityEquipmentId = eq2.Id, TicketNumber = "MTK-1001", Title = "Gantry cooling fan calibration warning", Description = "Preventive service alert triggered during morning QA scan.", Priority = "High", Status = MaintenanceTicketStatus.InProgress, ReportedAtUtc = nowUtc.AddHours(-5), AssignedTo = "maintenance_manager" },
                new MaintenanceTicket { HospitalId = hospitalId, BranchId = mainBranchId, FacilityEquipmentId = eq1.Id, TicketNumber = "MTK-1002", Title = "O2 sensor routine calibration", Description = "Scheduled calibration passed within 0.2% tolerance.", Priority = "Low", Status = MaintenanceTicketStatus.Resolved, ReportedAtUtc = nowUtc.AddDays(-7), ResolvedAtUtc = nowUtc.AddDays(-6), ResolutionNotes = "Replaced O2 cell and verified flow sensor.", AssignedTo = "maintenance_manager" }
            );

            dbContext.BiomedicalWasteLogs.AddRange(
                new BiomedicalWasteLog { HospitalId = hospitalId, BranchId = mainBranchId, ManifestNumber = "BMW-1001", WasteCategory = "Yellow - Infectious", WeightKg = 18.40m, CollectionDateUtc = nowUtc.AddDays(-1), DisposedByVendor = "EcoMed BioWaste Solutions", Notes = "Autoclaved and manifested per CPCB norms." },
                new BiomedicalWasteLog { HospitalId = hospitalId, BranchId = mainBranchId, ManifestNumber = "BMW-1002", WasteCategory = "White - Sharps", WeightKg = 4.25m, CollectionDateUtc = nowUtc.AddHours(-4), DisposedByVendor = "EcoMed BioWaste Solutions", Notes = "Puncture-proof sharps containers sealed." }
            );
            await dbContext.SaveChangesAsync(ct);
        }

        // 5. Telemedicine & Patient Feedback (visible in patient@hms.local Patient Portal!)
        if (!await dbContext.TelemedicineSessions.AnyAsync(t => t.HospitalId == hospitalId, ct))
        {
            var patient1 = patients["MRN-1001"]; // linked to patient@hms.local
            dbContext.TelemedicineSessions.AddRange(
                new TelemedicineSession
                {
                    HospitalId = hospitalId,
                    BranchId = mainBranchId,
                    AppointmentId = appointments["APT-1007"].Id,
                    PatientId = patient1.Id,
                    DoctorId = doctors["DOC-1001"].Id,
                    SessionNumber = "TEL-1001",
                    ScheduledStartUtc = nowUtc.AddDays(2).Date.AddHours(9).AddMinutes(30),
                    Status = TelemedicineSessionStatus.Scheduled,
                    VideoProvider = "HMS-WebRTC-Bridge",
                    MeetingJoinUrl = "https://telehealth.hms.local/room/TEL-1001",
                    PatientConsentRecorded = false,
                    ClinicalNotes = "Follow-up discussion of approved lipid panel & chest X-ray."
                },
                new TelemedicineSession
                {
                    HospitalId = hospitalId,
                    BranchId = mainBranchId,
                    PatientId = patients["MRN-1003"].Id,
                    DoctorId = doctors["DOC-1002"].Id,
                    SessionNumber = "TEL-1002",
                    ScheduledStartUtc = nowUtc.AddDays(-3),
                    Status = TelemedicineSessionStatus.Completed,
                    VideoProvider = "HMS-WebRTC-Bridge",
                    MeetingJoinUrl = "https://telehealth.hms.local/room/TEL-1002",
                    PatientConsentRecorded = true,
                    StartedAtUtc = nowUtc.AddDays(-3),
                    EndedAtUtc = nowUtc.AddDays(-3).AddMinutes(18),
                    ClinicalNotes = "Reviewed home BP diary; advised salt restriction."
                }
            );

            dbContext.PatientFeedbacks.AddRange(
                new PatientFeedback { HospitalId = hospitalId, PatientId = patient1.Id, Rating = 5, Category = "Clinical Care & Diagnostics", Comments = "Quick cardiology check-in, smooth lab sample collection, and clear online report access.", SubmittedAtUtc = nowUtc.AddDays(-1) },
                new PatientFeedback { HospitalId = hospitalId, PatientId = patients["MRN-1005"].Id, Rating = 5, Category = "Surgery & Nursing", Comments = "Attentive nursing care and transparent pre-authorization process.", SubmittedAtUtc = nowUtc.AddHours(-4) }
            );
            await dbContext.SaveChangesAsync(ct);
        }

        _ = invoices;
    }

    private static async Task EnsureAuditActivityAsync(
        HmsDbContext dbContext,
        Guid hospitalId,
        Guid mainBranchId,
        Dictionary<string, AppUser> usersByName,
        DateTime nowUtc,
        CancellationToken ct)
    {
        if (await dbContext.AuditLogs.CountAsync(ct) >= 8)
            return;

        usersByName.TryGetValue("super_administrator", out var superAdmin);
        usersByName.TryGetValue("hospital_administrator", out var hospAdmin);
        usersByName.TryGetValue("doctor", out var docUser);
        usersByName.TryGetValue("pharmacist", out var pharmUser);
        usersByName.TryGetValue("billing_executive", out var billUser);

        var logs = new AuditLog[]
        {
            new() { ActorUserId = superAdmin?.Id, ActorUserName = "super_administrator", ActorRoles = "Super Administrator", Module = "Platform", Action = "HospitalConfigured", EntityType = "Hospital", EntityId = hospitalId.ToString(), Description = "Verified multi-hospital tenant TEST01 and APEX02 configuration.", Status = AuditActionStatus.Success, IpAddress = "127.0.0.1", CreatedAtUtc = nowUtc.AddHours(-6) },
            new() { ActorUserId = hospAdmin?.Id, ActorUserName = "hospital_administrator", ActorRoles = "Hospital Administrator", HospitalId = hospitalId, BranchId = mainBranchId, Module = "RBAC", Action = "RoleCreated", EntityType = "AppRole", Description = "Configured hospital custom role Clinical Quality Coordinator.", Status = AuditActionStatus.Success, IpAddress = "127.0.0.1", CreatedAtUtc = nowUtc.AddHours(-5) },
            new() { ActorUserId = hospAdmin?.Id, ActorUserName = "hospital_administrator", ActorRoles = "Hospital Administrator", HospitalId = hospitalId, BranchId = mainBranchId, Module = "Organization", Action = "DepartmentsMapped", EntityType = "Department", Description = "Mapped 14 clinical and support departments across Main Campus & East Wing.", Status = AuditActionStatus.Success, IpAddress = "127.0.0.1", CreatedAtUtc = nowUtc.AddHours(-4) },
            new() { ActorUserId = docUser?.Id, ActorUserName = "doctor", ActorRoles = "Doctor", HospitalId = hospitalId, BranchId = mainBranchId, Module = "ClinicalEMR", Action = "ConsultationCompleted", EntityType = "Consultation", Description = "Completed OPD consultation CON-1002 and approved prescription RX-1002.", Status = AuditActionStatus.Success, IpAddress = "127.0.0.1", CreatedAtUtc = nowUtc.AddHours(-2) },
            new() { ActorUserId = pharmUser?.Id, ActorUserName = "pharmacist", ActorRoles = "Pharmacist", HospitalId = hospitalId, BranchId = mainBranchId, Module = "Pharmacy", Action = "FefoDispensed", EntityType = "PharmacySale", Description = "Dispensed prescription RX-1001 via FEFO lot allocation.", Status = AuditActionStatus.Success, IpAddress = "127.0.0.1", CreatedAtUtc = nowUtc.AddHours(-1) },
            new() { ActorUserId = billUser?.Id, ActorUserName = "billing_executive", ActorRoles = "Billing Executive", HospitalId = hospitalId, BranchId = mainBranchId, Module = "Billing", Action = "InvoicePosted", EntityType = "Invoice", Description = "Approved IPD invoice INV-1002 and synchronized GL journal entry JRN-1003.", Status = AuditActionStatus.Success, IpAddress = "127.0.0.1", CreatedAtUtc = nowUtc.AddMinutes(-35) }
        };

        dbContext.AuditLogs.AddRange(logs);
        await dbContext.SaveChangesAsync(ct);
    }
}
