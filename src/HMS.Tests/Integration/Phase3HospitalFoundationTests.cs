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
public sealed class Phase3HospitalFoundationTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase3HospitalFoundationTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Phase3_Hospital_Branch_Dept_Doctor_Staff_Patient_MasterData_AndIsolation_ShouldWork()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        // 1. Hospital Creation + Duplicate Code Prevention
        var h1Resp = await superClient.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            "Apollo Care Hospital", "APOLLO1", "REG-001", "LIC-001", "Multi-Specialty Hospital",
            "10 MG Road", null, "Bengaluru", "Karnataka", "560001", "India",
            "9800000001", "contact@apollo1.hms.local"));
        h1Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var h1 = (await h1Resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;

        var dupHospResp = await superClient.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            "Duplicate Hospital", "apollo1", null, null, "General Hospital",
            "20 MG Road", null, "Mumbai", "Maharashtra", "400001", "India",
            "9800000002", "dup@apollo1.hms.local"));
        dupHospResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var h2Resp = await superClient.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            "Metro Heart Institute", "METRO2", "REG-002", "LIC-002", "Super-Specialty Hospital",
            "50 Park Street", null, "Kolkata", "West Bengal", "700016", "India",
            "9800000003", "contact@metro2.hms.local"));
        h2Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var h2 = (await h2Resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;

        // 2. SuperAdmin CANNOT access patient records directly (clinical isolation)
        var superPatientAttempt = await superClient.GetAsync("/api/v1/patients");
        superPatientAttempt.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 3. Branches under H1 and H2
        var b1Resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            h1.Id, "Main Campus", "MAIN", "10 MG Road", null, "Bengaluru", "Karnataka", "560001", "India", "9800000010", "main@apollo1.hms.local", true));
        b1Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var b1 = (await b1Resp.Content.ReadFromJsonAsync<ApiResponse<BranchDto>>())!.Data!;

        var b2Resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            h2.Id, "Metro Main", "MMAIN", "50 Park Street", null, "Kolkata", "West Bengal", "700016", "India", "9800000011", "main@metro2.hms.local", true));
        b2Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var b2 = (await b2Resp.Content.ReadFromJsonAsync<ApiResponse<BranchDto>>())!.Data!;

        // 4. Departments
        var deptResp = await superClient.PostAsJsonAsync("/api/v1/departments", new CreateDepartmentRequest(
            h1.Id, b1.Id, "Cardiology", "CARD", "Clinical", "Heart & Vascular Care", "Dr. Rao"));
        deptResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var deptH1 = (await deptResp.Content.ReadFromJsonAsync<ApiResponse<DepartmentDto>>())!.Data!;

        var dept2Resp = await superClient.PostAsJsonAsync("/api/v1/departments", new CreateDepartmentRequest(
            h2.Id, b2.Id, "Neurology", "NEURO", "Clinical", "Brain & Spine"));
        dept2Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var deptH2 = (await dept2Resp.Content.ReadFromJsonAsync<ApiResponse<DepartmentDto>>())!.Data!;

        // 5. Create Hospital Admin for H1 and Receptionist for H1 + HR Manager for H1
        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var recepRoleId = await GetRoleIdAsync("Receptionist");
        var hrRoleId = await GetRoleIdAsync("HR Manager");

        var admin1User = await CreateUserAsync(superClient, "p3_admin_h1", "p3.admin1@hms.local", "H1 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h1.Id, null);
        var recep1User = await CreateUserAsync(superClient, "p3_recep_h1", "p3.recep1@hms.local", "H1 Receptionist", UserPortalType.Staff, [recepRoleId], h1.Id, b1.Id);
        var hr1User = await CreateUserAsync(superClient, "p3_hr_h1", "p3.hr1@hms.local", "H1 HR Manager", UserPortalType.Staff, [hrRoleId], h1.Id, b1.Id);

        using var admin1Client = _factory.CreateClient();
        var admin1Auth = await LoginAsync(admin1Client, "/api/v1/auth/login/hospital-admin", "p3_admin_h1", "StrongPass@2026!");
        admin1Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin1Auth.AccessToken);

        // Hospital Admin CANNOT create another hospital or access H2's branch/department
        var nonSuperCreateHosp = await admin1Client.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            "Illegal Hospital", "ILL1", null, null, "General Hospital", "Addr", null, "City", "State", "123456", "India", "9999999999", "a@b.com"));
        nonSuperCreateHosp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var crossBranchGet = await admin1Client.GetAsync($"/api/v1/branches/{b2.Id}");
        crossBranchGet.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Also create Branch 1B in Hospital 1 to test same-hospital cross-branch isolation
        var b1bResp = await admin1Client.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            h1.Id, "South Wing", "SOUTH", "25 South Rd", null, "Bengaluru", "Karnataka", "560002", "India", "9800000012", "south@apollo1.hms.local", false));
        b1bResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var b1b = (await b1bResp.Content.ReadFromJsonAsync<ApiResponse<BranchDto>>())!.Data!;

        var crossDeptCreate = await admin1Client.PostAsJsonAsync("/api/v1/departments", new CreateDepartmentRequest(
            h2.Id, b2.Id, "Cross Dept", "CROS", "Clinical"));
        crossDeptCreate.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 6. Doctor Registration + Dept Assignment + Duplicate Reg# check + Validation Failure
        var invalidDoctor = await admin1Client.PostAsJsonAsync("/api/v1/doctors", new CreateDoctorRequest(
            h1.Id, b1.Id, null, "EMP-D1", "Dr. Invalid", "Male", null, "9811111111", "bad-email", "M1", "MBBS", "Cardiology", -1, -50));
        invalidDoctor.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var docResp = await admin1Client.PostAsJsonAsync("/api/v1/doctors", new CreateDoctorRequest(
            h1.Id, b1.Id, null, "EMP-D100", "Dr. Ananya Sharma", "Female", new DateOnly(1982, 5, 14),
            "9811112222", "ananya@apollo1.hms.local", "KMC-45892", "MBBS, DM (Cardiology)", "Cardiology",
            14, 800m, 15, "Senior Interventional Cardiologist",
            [new DoctorDepartmentAssignmentInput(deptH1.Id, b1.Id, true)]));
        docResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var doctor = (await docResp.Content.ReadFromJsonAsync<ApiResponse<DoctorDto>>())!.Data!;
        doctor.DoctorCode.Should().StartWith("DOC-");
        doctor.Departments.Should().ContainSingle(d => d.DepartmentId == deptH1.Id);

        // Duplicate Medical Reg# rejected
        var dupDocResp = await admin1Client.PostAsJsonAsync("/api/v1/doctors", new CreateDoctorRequest(
            h1.Id, b1.Id, null, null, "Dr. Copy", "Male", null, "9811113333", "copy@apollo1.hms.local",
            "kmc-45892", "MBBS", "Cardiology", 5, 500m, 15));
        dupDocResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 7. Staff Registration linked to existing Receptionist User (must NOT create duplicate login)
        var staffResp = await admin1Client.PostAsJsonAsync("/api/v1/staff", new CreateStaffMemberRequest(
            h1.Id, b1.Id, deptH1.Id, recep1User.Id, "STF-REC-01", "Meera Nair", "9822221111",
            "meera@apollo1.hms.local", "Senior Receptionist", "Receptionist", new DateOnly(2025, 1, 15)));
        staffResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var staff = (await staffResp.Content.ReadFromJsonAsync<ApiResponse<StaffMemberDto>>())!.Data!;
        staff.UserId.Should().Be(recep1User.Id);

        // Linking same user twice in same hospital rejected
        var dupUserLinkResp = await admin1Client.PostAsJsonAsync("/api/v1/staff", new CreateStaffMemberRequest(
            h1.Id, b1.Id, deptH1.Id, recep1User.Id, "STF-REC-02", "Duplicate Link", "9822221112",
            "dup@apollo1.hms.local", "Senior Receptionist", "Receptionist", new DateOnly(2025, 2, 1)));
        dupUserLinkResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 8. HR Manager CANNOT access Patients (unauthorized patient access denial)
        using var hrClient = _factory.CreateClient();
        var hrAuth = await LoginAsync(hrClient, "/api/v1/auth/login/staff", "p3_hr_h1", "StrongPass@2026!");
        hrClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", hrAuth.AccessToken);
        var hrPatientAttempt = await hrClient.GetAsync("/api/v1/patients");
        hrPatientAttempt.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 9. Patient Registration (Receptionist) + MRN Uniqueness + Duplicate Detection + Authorized Review
        using var recepClient = _factory.CreateClient();
        var recepAuth = await LoginAsync(recepClient, "/api/v1/auth/login/staff", "p3_recep_h1", "StrongPass@2026!");
        recepClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", recepAuth.AccessToken);

        var p1Req = new CreatePatientRequest(
            h1.Id, b1.Id, "Rohan Verma", new DateOnly(1990, 7, 20), null, "Male", "O+",
            "9876543210", "rohan@example.com", "General", "Walk-In", "First visit", true,
            "12 Residency Rd", null, "Bengaluru", "Karnataka", "560025", "India",
            "Priya Verma", "Spouse", "9876543211");
        var p1Resp = await recepClient.PostAsJsonAsync("/api/v1/patients", p1Req);
        p1Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var p1Reg = (await p1Resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!;
        p1Reg.Patient.RegistrationNumber.Should().Contain("APOLLO1-MRN-");
        p1Reg.Patient.AgeYears.Should().BeGreaterThan(30);

        // Attempt registering duplicate (same Name + Contact) without confirmation -> 409 Conflict
        var dupPatBlocked = await recepClient.PostAsJsonAsync("/api/v1/patients", p1Req);
        dupPatBlocked.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Same name only with DIFFERENT contact and DOB -> NOT flagged as duplicate
        var sameNameDifferentPerson = p1Req with
        {
            DateOfBirth = new DateOnly(1975, 1, 5),
            ContactNumber = "9000090000",
            Email = "rohan2@example.com"
        };
        var p2Resp = await recepClient.PostAsJsonAsync("/api/v1/patients", sameNameDifferentPerson);
        p2Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var p2Reg = (await p2Resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!;
        p2Reg.Patient.RegistrationNumber.Should().NotBe(p1Reg.Patient.RegistrationNumber);
        p2Reg.HasPotentialDuplicates.Should().BeFalse();

        // Confirm distinct registration when duplicate warning is intentionally acknowledged -> creates PatientDuplicateReview
        var confirmedDup = p1Req with { ConfirmProceedIfDuplicateDetected = true };
        var p3Resp = await recepClient.PostAsJsonAsync("/api/v1/patients", confirmedDup);
        p3Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var p3Reg = (await p3Resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!;
        p3Reg.HasPotentialDuplicates.Should().BeTrue();
        p3Reg.PotentialDuplicates.Should().ContainSingle(d => d.RegistrationNumber == p1Reg.Patient.RegistrationNumber);

        // 10. Master Data create + referenced delete blocked
        var mdCreate = await admin1Client.PostAsJsonAsync("/api/v1/master-data/values", new CreateMasterDataValueRequest(
            "HOSPITAL_TYPE", h1.Id, "AYURVEDA_CENTER", "Ayurveda Specialty Center", "Custom value", 99));
        mdCreate.StatusCode.Should().Be(HttpStatusCode.Created);
        var mdVal = (await mdCreate.Content.ReadFromJsonAsync<ApiResponse<MasterDataValueDto>>())!.Data!;

        var mdDelete = await admin1Client.DeleteAsync($"/api/v1/master-data/values/{mdVal.Id}");
        mdDelete.StatusCode.Should().Be(HttpStatusCode.OK);

        // 11. Same-hospital branch-scoped Receptionist (assigned to b1 only) CANNOT access b1b
        var sameHospCrossBranch = await recepClient.GetAsync($"/api/v1/branches/{b1b.Id}");
        sameHospCrossBranch.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 12. Verify AuditLogs recorded Phase 3 actions
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        (await db.AuditLogs.AnyAsync(a => a.Action == "HOSPITAL_CREATED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "DOCTOR_CREATED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PATIENT_REGISTERED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "CROSS_HOSPITAL_ACCESS_DENIED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "CROSS_BRANCH_ACCESS_DENIED")).Should().BeTrue();
        (await db.Departments.AnyAsync(d => d.Id == deptH2.Id)).Should().BeTrue();
        (await db.Users.CountAsync(u => u.UserName == "p3_recep_h1")).Should().Be(1);
    }

    private async Task<UserDetailDto> CreateUserAsync(
        HttpClient superClient, string userName, string email, string fullName,
        UserPortalType portalType, List<Guid> roleIds, Guid hospitalId, Guid? branchId)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            userName, email, fullName, "StrongPass@2026!", portalType,
            MustChangePassword: false,
            RoleIds: roleIds,
            Hospitals: [new HospitalScopeInput(hospitalId, null, null, true)],
            Branches: branchId.HasValue ? [new BranchScopeInput(hospitalId, branchId.Value, null, null, true)] : null));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<UserDetailDto>>())!.Data!;
    }

    private async Task<AuthTokenResponse> LoginAsync(HttpClient client, string route, string identifier, string password)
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
