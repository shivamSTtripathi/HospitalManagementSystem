using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;
using HMS.Infrastructure.Persistence;
using HMS.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HMS.Tests.Integration;

[Collection(HmsIntegrationCollection.Name)]
public sealed class Phase9OperationalModulesTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase9OperationalModulesTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Phase9_OtBloodBankHrPayrollAmbulanceMaintenanceAndTelemedicinePortal_EndToEnd_ShouldWork()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        var h1 = await CreateHospitalAsync(superClient, "Phase9 Multi Ops Hospital", "P9HOSP1");
        var h2 = await CreateHospitalAsync(superClient, "Phase9 Remote Hospital", "P9HOSP2");

        var b1 = await CreateBranchAsync(superClient, h1.Id, "Surgical & Critical Wing", "P9B1A");
        var b2 = await CreateBranchAsync(superClient, h2.Id, "Remote Wing", "P9B2A");

        var deptSurg = await CreateDepartmentAsync(superClient, h1.Id, b1.Id, "General Surgery", "P9SURG");
        _ = await CreateDepartmentAsync(superClient, h2.Id, b2.Id, "Surgery", "P9RSURG");

        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var recepRoleId = await GetRoleIdAsync("Receptionist");
        var patRegRoleId = await GetRoleIdAsync("Patient Registration Officer");
        var surgeonRoleId = await GetRoleIdAsync("Surgeon");
        var otRoleId = await GetRoleIdAsync("OT Staff");
        var bbRoleId = await GetRoleIdAsync("Blood Bank Officer");
        var payrollRoleId = await GetRoleIdAsync("Payroll Officer");
        var ambRoleId = await GetRoleIdAsync("Ambulance Coordinator");
        var maintRoleId = await GetRoleIdAsync("Maintenance Manager");
        var patientRoleId = await GetRoleIdAsync("Patient");

        _ = await CreateUserAsync(superClient, "p9_admin_h1", "p9.admin1@hms.local", "P9 H1 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h1.Id, null);
        _ = await CreateUserAsync(superClient, "p9_admin_h2", "p9.admin2@hms.local", "P9 H2 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h2.Id, null);
        _ = await CreateUserAsync(superClient, "p9_recep_h1", "p9.recep1@hms.local", "P9 Recep", UserPortalType.Staff, [recepRoleId, patRegRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p9_surg_h1", "p9.surg1@hms.local", "Dr. Rajesh Kapoor", UserPortalType.Staff, [surgeonRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p9_ot_h1", "p9.ot1@hms.local", "OT Nurse Rekha", UserPortalType.Staff, [otRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p9_bb_h1", "p9.bb1@hms.local", "BB Officer Sameer", UserPortalType.Staff, [bbRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p9_pay_h1", "p9.pay1@hms.local", "Payroll Officer Neha", UserPortalType.Staff, [payrollRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p9_amb_h1", "p9.amb1@hms.local", "Amb Coord Tarun", UserPortalType.Staff, [ambRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p9_mnt_h1", "p9.mnt1@hms.local", "Maint Mgr Rohit", UserPortalType.Staff, [maintRoleId], h1.Id, b1.Id);
        var patUser1 = await CreateUserAsync(superClient, "p9_patient1", "p9.pat1@hms.local", "Meenakshi Iyer", UserPortalType.Patient, [patientRoleId], h1.Id, b1.Id);
        var patUser2 = await CreateUserAsync(superClient, "p9_patient2", "p9.pat2@hms.local", "Other Portal User", UserPortalType.Patient, [patientRoleId], h1.Id, b1.Id);

        var admin1Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p9_admin_h1", "StrongPass@2026!");
        var admin2Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p9_admin_h2", "StrongPass@2026!");
        var recepClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p9_recep_h1", "StrongPass@2026!");
        var surgeonClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p9_surg_h1", "StrongPass@2026!");
        var otClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p9_ot_h1", "StrongPass@2026!");
        var bbClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p9_bb_h1", "StrongPass@2026!");
        var payClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p9_pay_h1", "StrongPass@2026!");
        var ambClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p9_amb_h1", "StrongPass@2026!");
        var mntClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p9_mnt_h1", "StrongPass@2026!");
        var portal1Client = await CreateAuthedClientAsync("/api/v1/auth/login/patient", "p9_patient1", "StrongPass@2026!");
        var portal2Client = await CreateAuthedClientAsync("/api/v1/auth/login/patient", "p9_patient2", "StrongPass@2026!");

        var doc1 = await CreateDoctorAsync(admin1Client, h1.Id, b1.Id, deptSurg.Id, "P9-MCI-001", "Dr. Rajesh Kapoor", "rajesh@p9.hms.local");
        var p1 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Meenakshi Iyer", "9825500001");
        var staff1 = await CreateStaffAsync(admin1Client, h1.Id, b1.Id, deptSurg.Id, "P9-EMP-001", "Sister Kavita", "kavita.staff@p9.hms.local");

        // Link patUser1 to p1 so portal1Client owns p1 strictly via UserId
        using (var linkScope = _factory.Services.CreateScope())
        {
            var dbLink = linkScope.ServiceProvider.GetRequiredService<HmsDbContext>();
            var ent = await dbLink.Patients.FirstAsync(x => x.Id == p1.Id);
            ent.UserId = patUser1.Id;
            await dbLink.SaveChangesAsync();
        }

        // 1. OPERATION THEATRE: OVERLAP GUARD & PRE-OP CHECKLIST GATE
        var otResp = await otClient.PostAsJsonAsync("/api/v1/operationtheatre/theatres", new CreateOperatingTheatreRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, Code = "OT-MAIN-1", Name = "Modular Surgical Suite 1", TheatreType = "Laparoscopic"
        });
        otResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var ot = (await otResp.Content.ReadFromJsonAsync<ApiResponse<OperatingTheatreDto>>())!.Data!;

        var sStart = DateTime.UtcNow.AddHours(3);
        var surgResp = await surgeonClient.PostAsJsonAsync("/api/v1/operationtheatre/surgeries", new ScheduleSurgeryRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, OperatingTheatreId = ot.Id, PatientId = p1.Id,
            LeadSurgeonDoctorId = doc1.Id, ProcedureName = "Laparoscopic Cholecystectomy",
            ScheduledStartUtc = sStart, ScheduledEndUtc = sStart.AddHours(2), Priority = "Elective"
        });
        surgResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var surgery = (await surgResp.Content.ReadFromJsonAsync<ApiResponse<SurgeryScheduleDto>>())!.Data!;

        // Overlapping surgery in same OT blocked (409)
        (await surgeonClient.PostAsJsonAsync("/api/v1/operationtheatre/surgeries", new ScheduleSurgeryRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, OperatingTheatreId = ot.Id, PatientId = p1.Id,
            LeadSurgeonDoctorId = doc1.Id, ProcedureName = "Overlap Test",
            ScheduledStartUtc = sStart.AddMinutes(45), ScheduledEndUtc = sStart.AddHours(3)
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Cannot start surgery before pre-op safety checklist + signed consent (409)
        (await otClient.PostAsync($"/api/v1/operationtheatre/surgeries/{surgery.Id}/start", null))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await otClient.PostAsJsonAsync($"/api/v1/operationtheatre/surgeries/{surgery.Id}/pre-op", new CompletePreOpChecklistRequest
        {
            PreOpChecklistCompleted = true, ConsentSigned = true, AnesthesiaType = "General Anesthesia"
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        (await otClient.PostAsync($"/api/v1/operationtheatre/surgeries/{surgery.Id}/start", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var compOtResp = await surgeonClient.PostAsJsonAsync($"/api/v1/operationtheatre/surgeries/{surgery.Id}/complete", new CompleteSurgeryRequest
        {
            AnesthesiaNotes = "Uneventful induction & extubation",
            OperativeFindings = "No intra-operative complications; hemostasis achieved",
            PostOpInstructions = "NPO 6 hours, IV fluids & analgesia"
        });
        compOtResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await compOtResp.Content.ReadFromJsonAsync<ApiResponse<SurgeryScheduleDto>>())!.Data!.Status.Should().Be(SurgeryStatus.Completed);

        // 2. BLOOD BANK: SCREENING & CROSS-MATCH GATE
        var donorResp = await bbClient.PostAsJsonAsync("/api/v1/bloodbank/donors", new CreateBloodDonorRequest
        {
            HospitalId = h1.Id, FullName = "Voluntary Donor Aman", BloodGroup = "O+", DateOfBirth = new DateOnly(1993, 4, 10), Phone = "9820099111"
        });
        donorResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var donor = (await donorResp.Content.ReadFromJsonAsync<ApiResponse<BloodDonorDto>>())!.Data!;

        var bagResp = await bbClient.PostAsJsonAsync("/api/v1/bloodbank/bags", new CollectBloodBagRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, BloodDonorId = donor.Id, BagNumber = "BAG-O-101",
            BloodGroup = "O+", ComponentType = "PRBC", VolumeMl = 350, ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
        });
        bagResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var bag = (await bagResp.Content.ReadFromJsonAsync<ApiResponse<BloodBagDto>>())!.Data!;

        // Cannot issue Quarantined bag (409)
        (await bbClient.PostAsJsonAsync("/api/v1/bloodbank/transfusions/issue", new IssueBloodBagRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, BloodBagInventoryId = bag.Id, PatientId = p1.Id, CrossMatchStatus = "Compatible"
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await bbClient.PostAsJsonAsync($"/api/v1/bloodbank/bags/{bag.Id}/screen", new ScreenBloodBagRequest
        {
            ScreeningStatus = BloodScreeningStatus.SafeCleared
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        // Incompatible cross-match blocked (409); Compatible issues bag (201)
        (await bbClient.PostAsJsonAsync("/api/v1/bloodbank/transfusions/issue", new IssueBloodBagRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, BloodBagInventoryId = bag.Id, PatientId = p1.Id, CrossMatchStatus = "Incompatible"
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await bbClient.PostAsJsonAsync("/api/v1/bloodbank/transfusions/issue", new IssueBloodBagRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, BloodBagInventoryId = bag.Id, PatientId = p1.Id, CrossMatchStatus = "Compatible"
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        // 3. HR LEAVE PRORATION & MONTHLY PAYROLL EXECUTION
        var payMonth = new DateOnly(2026, 12, 1);
        var leaveResp = await payClient.PostAsJsonAsync("/api/v1/hrpayroll/leaves", new ApplyStaffLeaveRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, StaffMemberId = staff1.Id,
            LeaveType = LeaveType.Unpaid, StartDate = payMonth.AddDays(4), EndDate = payMonth.AddDays(6), Reason = "Personal unpaid leave (3 days)"
        });
        leaveResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var leave = (await leaveResp.Content.ReadFromJsonAsync<ApiResponse<StaffLeaveDto>>())!.Data!;

        (await payClient.PostAsJsonAsync($"/api/v1/hrpayroll/leaves/{leave.Id}/decide", new DecideStaffLeaveRequest { Approve = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await payClient.PutAsJsonAsync("/api/v1/hrpayroll/salary-structures", new UpsertSalaryStructureRequest
        {
            HospitalId = h1.Id, StaffMemberId = staff1.Id,
            BasicSalary = 30000m, TaxDeduction = 2000m, EffectiveFrom = payMonth
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        var runResp = await payClient.PostAsJsonAsync("/api/v1/hrpayroll/payroll-runs", new RunPayrollRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, Year = 2026, Month = 12
        });
        runResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var payroll = (await runResp.Content.ReadFromJsonAsync<ApiResponse<PayrollRunDto>>())!.Data!;
        var slip = payroll.Payslips.Single(s => s.StaffMemberId == staff1.Id);
        slip.UnpaidLeaveDays.Should().Be(3);
        slip.WorkingDays.Should().Be(27);
        slip.NetPay.Should().Be(25000.00m); // 30000 - 2000 tax - 3000 (3 unpaid days)

        // 4. AMBULANCE, EQUIPMENT, MAINTENANCE & BIOMEDICAL WASTE
        var vehResp = await ambClient.PostAsJsonAsync("/api/v1/facilityoperations/ambulances", new CreateAmbulanceVehicleRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, VehicleNumber = "MH12-AMB-09", VehicleType = "ALS", DriverName = "Ramesh", OdometerKm = 1000
        });
        vehResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var vehicle = (await vehResp.Content.ReadFromJsonAsync<ApiResponse<AmbulanceVehicleDto>>())!.Data!;

        var tripResp = await ambClient.PostAsJsonAsync("/api/v1/facilityoperations/ambulance-trips/dispatch", new DispatchAmbulanceRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, AmbulanceVehicleId = vehicle.Id, PatientId = p1.Id,
            PickupLocation = "Koregaon Park", DropLocation = "Hospital ER"
        });
        tripResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var trip = (await tripResp.Content.ReadFromJsonAsync<ApiResponse<AmbulanceTripDto>>())!.Data!;

        // Double dispatch while OnTrip blocked (409)
        (await ambClient.PostAsJsonAsync("/api/v1/facilityoperations/ambulance-trips/dispatch", new DispatchAmbulanceRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, AmbulanceVehicleId = vehicle.Id, PickupLocation = "A", DropLocation = "B"
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await ambClient.PostAsJsonAsync($"/api/v1/facilityoperations/ambulance-trips/{trip.Id}/complete", new CompleteAmbulanceTripRequest { DistanceKm = 18 }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var eqResp = await mntClient.PostAsJsonAsync("/api/v1/facilityoperations/equipment", new CreateFacilityEquipmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptSurg.Id, AssetCode = "EQ-VENT-9", Name = "ICU Ventilator"
        });
        eqResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var eq = (await eqResp.Content.ReadFromJsonAsync<ApiResponse<FacilityEquipmentDto>>())!.Data!;

        var tktResp = await mntClient.PostAsJsonAsync("/api/v1/facilityoperations/tickets", new CreateMaintenanceTicketRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, FacilityEquipmentId = eq.Id, Title = "O2 Sensor Calibration", Description = "Scheduled calibration"
        });
        tktResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var tkt = (await tktResp.Content.ReadFromJsonAsync<ApiResponse<MaintenanceTicketDto>>())!.Data!;

        (await mntClient.PostAsJsonAsync($"/api/v1/facilityoperations/tickets/{tkt.Id}/resolve", new ResolveMaintenanceTicketRequest
        {
            ResolutionNotes = "Calibrated and passed QC test"
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        (await mntClient.PostAsJsonAsync("/api/v1/facilityoperations/waste-logs", new CreateBiomedicalWasteLogRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, WasteCategory = "Yellow - Infectious", WeightKg = 14.5m, DisposedByVendor = "EcoMed Bio-Waste"
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        // 5. TELEMEDICINE & STRICT SELF-SCOPED PATIENT PORTAL
        var telResp = await surgeonClient.PostAsJsonAsync("/api/v1/telemedicine/sessions", new ScheduleTelemedicineSessionRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, PatientId = p1.Id, DoctorId = doc1.Id,
            ScheduledStartUtc = DateTime.UtcNow.AddMinutes(30), PatientConsentRecorded = false
        });
        telResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var tel = (await telResp.Content.ReadFromJsonAsync<ApiResponse<TelemedicineSessionDto>>())!.Data!;
        tel.MeetingJoinUrl.Should().Contain(tel.SessionNumber);

        // Doctor cannot start telemedicine before patient records consent (409)
        (await surgeonClient.PostAsync($"/api/v1/telemedicine/sessions/{tel.Id}/start", null))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Different patient portal user CANNOT read p1 summary or consent to p1 session (403)
        (await portal2Client.GetAsync("/api/v1/patientportal/summary")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Authenticated Patient p1 views own summary, consents to session, and submits feedback
        var sumResp = await portal1Client.GetAsync("/api/v1/patientportal/summary");
        sumResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var portalSum = (await sumResp.Content.ReadFromJsonAsync<ApiResponse<PatientPortalSummaryDto>>())!.Data!;
        portalSum.PatientId.Should().Be(p1.Id);
        portalSum.TelemedicineSessions.Should().ContainSingle(s => s.Id == tel.Id);

        (await portal1Client.PostAsync($"/api/v1/patientportal/telemedicine/{tel.Id}/consent", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await portal1Client.PostAsJsonAsync("/api/v1/patientportal/feedback", new SubmitPatientFeedbackRequest
        {
            Rating = 5, Category = "Telemedicine", Comments = "Clear instructions and swift surgical scheduling"
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        // Doctor starts and completes session once consented
        (await surgeonClient.PostAsync($"/api/v1/telemedicine/sessions/{tel.Id}/start", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await surgeonClient.PostAsJsonAsync($"/api/v1/telemedicine/sessions/{tel.Id}/complete", new CompleteTelemedicineSessionRequest
        {
            ClinicalNotes = "Post-op incision healing cleanly; continue oral analgesics"
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        // 6. CROSS-HOSPITAL ISOLATION & AUDIT LOGS
        (await admin2Client.GetAsync($"/api/v1/operationtheatre/surgeries?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/bloodbank/bags?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/hrpayroll/payroll-runs?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/telemedicine/sessions?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        (await db.AuditLogs.AnyAsync(a => a.Action == "SURGERY_COMPLETED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "BLOOD_BAG_ISSUED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PAYROLL_RUN_PROCESSED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "AMBULANCE_DISPATCHED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "TELEMEDICINE_PATIENT_CONSENTED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "TELEMEDICINE_SESSION_COMPLETED")).Should().BeTrue();
    }

    private async Task<HttpClient> CreateAuthedClientAsync(string loginRoute, string username, string password)
    {
        var client = _factory.CreateClient();
        var auth = await LoginAsync(client, loginRoute, username, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static async Task<HospitalDto> CreateHospitalAsync(HttpClient superClient, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            name, code, $"REG-{code}", $"LIC-{code}", "Super-Specialty",
            "900 Surgical Ave", null, "Pune", "Maharashtra", "411001", "India",
            "9820000091", $"info@{code.ToLowerInvariant()}.hms.local"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient superClient, Guid hospitalId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            hospitalId, name, code, "900 Surgical Ave", null, "Pune", "Maharashtra", "411001", "India",
            "9820000092", $"branch@{code.ToLowerInvariant()}.hms.local", true));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<BranchDto>>())!.Data!;
    }

    private static async Task<DepartmentDto> CreateDepartmentAsync(HttpClient superClient, Guid hospitalId, Guid branchId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/departments", new CreateDepartmentRequest(
            hospitalId, branchId, name, code, "Clinical"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DepartmentDto>>())!.Data!;
    }

    private static async Task<DoctorDto> CreateDoctorAsync(
        HttpClient client, Guid hospitalId, Guid branchId, Guid departmentId,
        string regNo, string fullName, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/doctors", new CreateDoctorRequest(
            hospitalId, branchId, null, null, fullName, "Male", new DateOnly(1975, 1, 20),
            "9833000091", email, regNo, "MBBS, MS", "General Surgery", 18, 900m, 25, null,
            [new DoctorDepartmentAssignmentInput(departmentId, branchId, true)]));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DoctorDto>>())!.Data!;
    }

    private static async Task<StaffMemberDto> CreateStaffAsync(
        HttpClient client, Guid hospitalId, Guid branchId, Guid departmentId,
        string code, string fullName, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/staff", new CreateStaffMemberRequest(
            hospitalId, branchId, departmentId, null, code, fullName,
            "9834000091", email, "Staff Nurse", "Nurse", new DateOnly(2024, 1, 10)));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<StaffMemberDto>>())!.Data!;
    }

    private static async Task<PatientDto> CreatePatientAsync(
        HttpClient client, Guid hospitalId, Guid branchId, string fullName, string contact)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/patients", new CreatePatientRequest(
            hospitalId, branchId, fullName, new DateOnly(1991, 3, 18), null, "Female", "O+",
            contact, $"{fullName.Replace(" ", ".").ToLowerInvariant()}@p9example.com", "General", "Walk-In",
            null, true, "55 Koregaon Park", null, "Pune", "Maharashtra", "411001", "India",
            "Kin", "Spouse", "9899000091"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!.Patient;
    }

    private static async Task<UserDetailDto> CreateUserAsync(
        HttpClient superClient, string userName, string email, string fullName,
        UserPortalType portalType, List<Guid> roleIds, Guid hospitalId, Guid? branchId)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            userName, email, fullName, "StrongPass@2026!", portalType,
            MustChangePassword: false,
            RoleIds: roleIds,
            Hospitals: [new HospitalScopeInput(hospitalId, null, null, true)],
            Branches: branchId.HasValue ? [new BranchScopeInput(hospitalId, branchId.Value, null, null, true)] : null,
            Departments: null));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<UserDetailDto>>())!.Data!;
    }

    private static async Task<AuthTokenResponse> LoginAsync(HttpClient client, string route, string identifier, string password)
    {
        var resp = await client.PostAsJsonAsync(route, new LoginRequest(identifier, password));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<AuthTokenResponse>>())!.Data!;
    }

    private async Task<Guid> GetRoleIdAsync(string roleName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        return (await db.Roles.FirstAsync(r => r.NormalizedName == roleName.ToUpperInvariant())).Id;
    }
}
