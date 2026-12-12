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
public sealed class Phase6DiagnosticsTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase6DiagnosticsTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Phase6_LisAndRadiology_EndToEnd_CriticalAlerts_TwoTierVerification_PacsAndIsolation_ShouldWork()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        var h1 = await CreateHospitalAsync(superClient, "Phase6 Diagnostics Hospital", "P6HOSP1");
        var h2 = await CreateHospitalAsync(superClient, "Phase6 Remote Hospital", "P6HOSP2");

        var b1 = await CreateBranchAsync(superClient, h1.Id, "Main Diagnostic Block", "P6B1A");
        var b2 = await CreateBranchAsync(superClient, h2.Id, "Remote Wing", "P6B2A");

        var deptMed = await CreateDepartmentAsync(superClient, h1.Id, b1.Id, "General Medicine", "P6MED");
        _ = await CreateDepartmentAsync(superClient, h2.Id, b2.Id, "Medicine", "P6RMED");

        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var recepRoleId = await GetRoleIdAsync("Receptionist");
        var patRegRoleId = await GetRoleIdAsync("Patient Registration Officer");
        var doctorRoleId = await GetRoleIdAsync("Doctor");
        var labTechRoleId = await GetRoleIdAsync("Laboratory Technician");
        var labMgrRoleId = await GetRoleIdAsync("Laboratory Manager");
        var radTechRoleId = await GetRoleIdAsync("Radiology Technician");
        var radRoleId = await GetRoleIdAsync("Radiologist");

        _ = await CreateUserAsync(superClient, "p6_admin_h1", "p6.admin1@hms.local", "P6 H1 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h1.Id, null);
        _ = await CreateUserAsync(superClient, "p6_admin_h2", "p6.admin2@hms.local", "P6 H2 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h2.Id, null);
        _ = await CreateUserAsync(superClient, "p6_recep_h1", "p6.recep1@hms.local", "P6 Recep", UserPortalType.Staff, [recepRoleId, patRegRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p6_doc_h1", "p6.doc1@hms.local", "Dr. Siddharth Rao", UserPortalType.Staff, [doctorRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p6_labtech_h1", "p6.labtech1@hms.local", "Lab Tech Aman", UserPortalType.Staff, [labTechRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p6_labmgr_h1", "p6.labmgr1@hms.local", "Lab Mgr Dr. Anita", UserPortalType.Staff, [labMgrRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p6_radtech_h1", "p6.radtech1@hms.local", "Rad Tech Deepak", UserPortalType.Staff, [radTechRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p6_rad_h1", "p6.rad1@hms.local", "Dr. Maya Nair", UserPortalType.Staff, [radRoleId], h1.Id, b1.Id);

        var admin1Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p6_admin_h1", "StrongPass@2026!");
        var admin2Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p6_admin_h2", "StrongPass@2026!");
        var recepClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p6_recep_h1", "StrongPass@2026!");
        var docClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p6_doc_h1", "StrongPass@2026!");
        var labTechClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p6_labtech_h1", "StrongPass@2026!");
        var labMgrClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p6_labmgr_h1", "StrongPass@2026!");
        var radTechClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p6_radtech_h1", "StrongPass@2026!");
        var radClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p6_rad_h1", "StrongPass@2026!");

        var doc1 = await CreateDoctorAsync(admin1Client, h1.Id, b1.Id, deptMed.Id, "P6-MCI-001", "Dr. Siddharth Rao", "siddharth@p6.hms.local");
        var p1 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Raghavendra Kulkarni", "9822200001");

        // 1. LAB MASTER, PROFILES & RBAC ISOLATION
        (await labTechClient.PostAsJsonAsync("/api/v1/lab/tests", new CreateLabTestMasterRequest
        {
            HospitalId = h1.Id, Code = "HACK", Name = "Unauthorized"
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var testK = await CreateLabTestAsync(admin1Client, h1.Id, "K_SERUM", "Serum Potassium", "Biochemistry", "Serum", "mEq/L", 3.5m, 5.1m, 2.8m, 6.2m);
        var testHgb = await CreateLabTestAsync(admin1Client, h1.Id, "HGB", "Hemoglobin", "Hematology", "Whole Blood", "g/dL", 13.0m, 17.0m, 7.0m, 20.0m);

        var profResp = await admin1Client.PostAsJsonAsync("/api/v1/lab/profiles", new CreateLabTestProfileRequest
        {
            HospitalId = h1.Id,
            ProfileCode = "ELECTRO_HGB",
            Name = "Urgent Electrolyte & Hb Panel",
            Category = "Biochemistry",
            Price = 550m,
            LabTestMasterIds = [testK.Id, testHgb.Id]
        });
        profResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var profile = (await profResp.Content.ReadFromJsonAsync<ApiResponse<LabTestProfileDto>>())!.Data!;

        // 2. LAB ORDER -> SPECIMEN BARCODE -> REJECT/RECOLLECT -> CRITICAL ALERT -> VERIFY & APPROVE
        (await recepClient.GetAsync("/api/v1/lab/orders")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var labOrderResp = await docClient.PostAsJsonAsync("/api/v1/lab/orders", new CreateLabOrderRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            PatientId = p1.Id,
            DoctorId = doc1.Id,
            Priority = DiagnosticPriority.Stat,
            ClinicalNotes = "Rule out hyperkalemia",
            LabTestProfileIds = [profile.Id]
        });
        labOrderResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var labOrder = (await labOrderResp.Content.ReadFromJsonAsync<ApiResponse<LabOrderDto>>())!.Data!;
        labOrder.Items.Should().HaveCount(2);

        var kItem = labOrder.Items.First(i => i.TestCode == "K_SERUM");
        var hgbItem = labOrder.Items.First(i => i.TestCode == "HGB");

        // Result entry before sample collection -> 409 Conflict
        (await labTechClient.PostAsJsonAsync($"/api/v1/lab/items/{kItem.Id}/enter-result", new EnterLabResultRequest { NumericResult = 4.2m }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Collect & barcode both items
        var collectResp = await labTechClient.PostAsJsonAsync($"/api/v1/lab/orders/{labOrder.Id}/collect-samples", new CollectLabSampleRequest());
        collectResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var collectedOrder = (await collectResp.Content.ReadFromJsonAsync<ApiResponse<LabOrderDto>>())!.Data!;
        collectedOrder.Status.Should().Be(LabOrderStatus.SampleCollected);
        collectedOrder.Items.All(i => !string.IsNullOrWhiteSpace(i.Barcode)).Should().BeTrue();

        // Reject HGB sample ("Hemolyzed specimen") then re-collect HGB
        (await labTechClient.PostAsJsonAsync($"/api/v1/lab/items/{hgbItem.Id}/reject-sample",
            new RejectLabSampleRequest { RejectionReason = "Grossly hemolyzed sample received" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await labTechClient.PostAsJsonAsync($"/api/v1/lab/orders/{labOrder.Id}/collect-samples",
            new CollectLabSampleRequest { OrderItemIds = [hgbItem.Id] }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        // Enter Critical Potassium 6.8 mEq/L -> triggers CriticalHigh + CriticalAlert!
        var enterKResp = await labTechClient.PostAsJsonAsync($"/api/v1/lab/items/{kItem.Id}/enter-result",
            new EnterLabResultRequest { NumericResult = 6.8m, Remarks = "Confirmed on repeat run" });
        enterKResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var kEntered = (await enterKResp.Content.ReadFromJsonAsync<ApiResponse<LabOrderItemDto>>())!.Data!;
        kEntered.AbnormalFlag.Should().Be(LabAbnormalFlag.CriticalHigh);

        var enterHgbResp = await labTechClient.PostAsJsonAsync($"/api/v1/lab/items/{hgbItem.Id}/enter-result",
            new EnterLabResultRequest { NumericResult = 14.5m });
        enterHgbResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Lab Technician CANNOT verify or approve (403 Forbidden)
        (await labTechClient.PostAsync($"/api/v1/lab/items/{kItem.Id}/verify", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await labTechClient.PostAsync($"/api/v1/lab/items/{kItem.Id}/approve", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Lab Manager CANNOT bypass verification directly to approval (409 Conflict)
        (await labMgrClient.PostAsync($"/api/v1/lab/items/{kItem.Id}/approve", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Two-tier Verify then Approve for both tests
        (await labMgrClient.PostAsync($"/api/v1/lab/items/{kItem.Id}/verify", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await labMgrClient.PostAsync($"/api/v1/lab/items/{hgbItem.Id}/verify", null)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await labMgrClient.PostAsync($"/api/v1/lab/items/{kItem.Id}/approve", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        var finalApprove = await labMgrClient.PostAsync($"/api/v1/lab/items/{hgbItem.Id}/approve", null);
        finalApprove.StatusCode.Should().Be(HttpStatusCode.OK);

        // Approved lab item cannot be overwritten (409 Conflict)
        (await labTechClient.PostAsJsonAsync($"/api/v1/lab/items/{kItem.Id}/enter-result", new EnterLabResultRequest { NumericResult = 4.0m }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Critical Alert retrieved & acknowledged by clinician
        var alertsResp = await docClient.GetAsync($"/api/v1/lab/critical-alerts?hospitalId={h1.Id}&isAcknowledged=false");
        alertsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var alerts = (await alertsResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<LabCriticalAlertDto>>>())!.Data!;
        alerts.Should().ContainSingle(a => a.LabOrderItemId == kItem.Id && a.Severity == LabAbnormalFlag.CriticalHigh);

        var ackResp = await docClient.PostAsJsonAsync($"/api/v1/lab/critical-alerts/{alerts[0].Id}/acknowledge",
            new AcknowledgeCriticalAlertRequest { Notes = "Started calcium gluconate + insulin-dextrose protocol" });
        ackResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Historical comparison & Lab Dashboard reflect live database metrics
        var hist = (await (await docClient.GetAsync($"/api/v1/lab/patients/{p1.Id}/history?testMasterId={testK.Id}"))
            .Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<LabPatientHistoryPointDto>>>())!.Data!;
        hist.Should().ContainSingle(h => h.NumericResult == 6.8m);

        var dash = (await (await labMgrClient.GetAsync($"/api/v1/lab/dashboard?hospitalId={h1.Id}"))
            .Content.ReadFromJsonAsync<ApiResponse<LabDashboardDto>>())!.Data!;
        dash.ApprovedCount.Should().BeGreaterThanOrEqualTo(1);

        // 3. RADIOLOGY SERVICES, ORDERS, PACS/DICOM ADAPTER & VERIFIED REPORT WORKFLOW
        var radSvcResp = await admin1Client.PostAsJsonAsync("/api/v1/radiology/services", new CreateRadiologyServiceRequest
        {
            HospitalId = h1.Id,
            Code = "CT_CHEST",
            Name = "HRCT Thorax",
            Modality = "CT",
            BodyPart = "Thorax",
            Price = 4200m,
            ContrastRequired = false,
            EstimatedMinutes = 25
        });
        radSvcResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var radSvc = (await radSvcResp.Content.ReadFromJsonAsync<ApiResponse<RadiologyServiceMasterDto>>())!.Data!;

        var radOrderResp = await docClient.PostAsJsonAsync("/api/v1/radiology/orders", new CreateRadiologyOrderRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            PatientId = p1.Id,
            DoctorId = doc1.Id,
            RadiologyServiceMasterId = radSvc.Id,
            Priority = DiagnosticPriority.Urgent,
            ClinicalIndication = "Acute dyspnea"
        });
        radOrderResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var radOrder = (await radOrderResp.Content.ReadFromJsonAsync<ApiResponse<RadiologyOrderDto>>())!.Data!;
        radOrder.AccessionNumber.Should().Contain("ACC-");

        // Radiology Technician schedules & records PACS DICOM study acquisition
        (await radTechClient.PostAsJsonAsync($"/api/v1/radiology/orders/{radOrder.Id}/schedule",
            new ScheduleRadiologyOrderRequest { ScheduledAtUtc = DateTime.UtcNow.AddMinutes(30) }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var acqResp = await radTechClient.PostAsJsonAsync($"/api/v1/radiology/orders/{radOrder.Id}/acquire-image",
            new AcquireRadiologyStudyRequest());
        acqResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var acquired = (await acqResp.Content.ReadFromJsonAsync<ApiResponse<RadiologyOrderDto>>())!.Data!;
        acquired.Status.Should().Be(RadiologyOrderStatus.ImageAcquired);
        acquired.StudyInstanceUid.Should().StartWith("2.25.");
        acquired.PacsStudyUrl.Should().Contain(acquired.AccessionNumber);

        // Radiology Technician CANNOT approve diagnostic reports (403 Forbidden)
        (await radTechClient.PostAsync($"/api/v1/radiology/orders/{radOrder.Id}/report/approve", null))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Radiologist drafts report -> cannot skip verify (409) -> Verify -> Approve -> locked against overwrite (409)
        var draftRadResp = await radClient.PutAsJsonAsync($"/api/v1/radiology/orders/{radOrder.Id}/report", new UpsertRadiologyReportRequest
        {
            Technique = "Thin-slice helical HRCT thorax",
            Findings = "Mild bilateral basal septal thickening, no pneumothorax or pleural effusion.",
            Impression = "Early mild pulmonary congestion.",
            Recommendations = "Clinical correlation advised."
        });
        draftRadResp.StatusCode.Should().Be(HttpStatusCode.OK);

        (await radClient.PostAsync($"/api/v1/radiology/orders/{radOrder.Id}/report/approve", null))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await radClient.PostAsync($"/api/v1/radiology/orders/{radOrder.Id}/report/verify", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var approveRadResp = await radClient.PostAsync($"/api/v1/radiology/orders/{radOrder.Id}/report/approve", null);
        approveRadResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await approveRadResp.Content.ReadFromJsonAsync<ApiResponse<RadiologyReportDto>>())!.Data!.Status
            .Should().Be(RadiologyReportStatus.Approved);

        (await radClient.PutAsJsonAsync($"/api/v1/radiology/orders/{radOrder.Id}/report", new UpsertRadiologyReportRequest
        {
            Findings = "Tampered",
            Impression = "Tampered"
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 4. CROSS-HOSPITAL ISOLATION & AUDIT LOGS VERIFICATION
        (await admin2Client.GetAsync($"/api/v1/lab/orders/{labOrder.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/radiology/orders/{radOrder.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        (await db.AuditLogs.AnyAsync(a => a.Action == "LAB_CRITICAL_ALERT_ACKNOWLEDGED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "LAB_RESULT_APPROVED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "RADIOLOGY_IMAGE_ACQUIRED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "RADIOLOGY_REPORT_APPROVED")).Should().BeTrue();
    }

    private static async Task<LabTestMasterDto> CreateLabTestAsync(
        HttpClient client, Guid hospitalId, string code, string name, string category, string sampleType,
        string unit, decimal low, decimal high, decimal critLow, decimal critHigh)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/lab/tests", new CreateLabTestMasterRequest
        {
            HospitalId = hospitalId,
            Code = code,
            Name = name,
            Category = category,
            SampleType = sampleType,
            Unit = unit,
            NormalRangeLow = low,
            NormalRangeHigh = high,
            CriticalLow = critLow,
            CriticalHigh = critHigh,
            Price = 300m,
            TurnaroundHours = 2
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<LabTestMasterDto>>())!.Data!;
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
            name, code, $"REG-{code}", $"LIC-{code}", "Diagnostic Center",
            "200 Lab Ave", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000061", $"info@{code.ToLowerInvariant()}.hms.local"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient superClient, Guid hospitalId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            hospitalId, name, code, "200 Lab Ave", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000062", $"branch@{code.ToLowerInvariant()}.hms.local", true));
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
            hospitalId, branchId, null, null, fullName, "Male", new DateOnly(1978, 8, 22),
            "9833000061", email, regNo, "MBBS, MD", "General Medicine", 15, 750m, 20, null,
            [new DoctorDepartmentAssignmentInput(departmentId, branchId, true)]));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DoctorDto>>())!.Data!;
    }

    private static async Task<PatientDto> CreatePatientAsync(
        HttpClient client, Guid hospitalId, Guid branchId, string fullName, string contact)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/patients", new CreatePatientRequest(
            hospitalId, branchId, fullName, new DateOnly(1985, 2, 10), null, "Male", "A+",
            contact, $"{fullName.Replace(" ", ".").ToLowerInvariant()}@p6example.com", "General", "Walk-In",
            null, true, "80 Dadar West", null, "Mumbai", "Maharashtra", "400028", "India",
            "Kin", "Spouse", "9899000061"));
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
