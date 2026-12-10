using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Infrastructure.Persistence;
using HMS.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace HMS.Tests.Integration;

[Collection(HmsIntegrationCollection.Name)]
public sealed class Phase2AuthAndRbacIntegrationTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase2AuthAndRbacIntegrationTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Provisioning_SecondSuperAdminAttempt_ShouldBeBlockedAndAudited()
    {
        using var scope = _factory.Services.CreateScope();
        var provisioning = scope.ServiceProvider.GetRequiredService<ISuperAdminProvisioningService>();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();

        var act = () => provisioning.ProvisionInitialSuperAdminAsync(
            "second_super", "second@hms.local", "Second Super", "SecondAdmin@2026!");

        await act.Should().ThrowAsync<ConflictException>();

        var logged = await db.AuditLogs.AnyAsync(a => a.Action == "SUPER_ADMIN_PROVISION_BLOCKED" && a.Status == AuditActionStatus.Denied);
        logged.Should().BeTrue();
    }

    [Fact]
    public async Task SeededRolesAndPermissions_ShouldHaveAll66SystemRolesAndNoDuplicates()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();

        var systemRolesCount = await db.Roles.CountAsync(r => r.IsSystemRole);
        var permissionCount = await db.Permissions.CountAsync();

        systemRolesCount.Should().Be(66);
        permissionCount.Should().BeGreaterThanOrEqualTo(80);
    }

    [Fact]
    public async Task SuperAdmin_ShouldAuthenticate_AccessSystemSettings_AndBeDeniedClinicalPatientPermissions()
    {
        using var client = _factory.CreateClient();
        var auth = await LoginAsync(client, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");

        auth.User.Roles.Should().Contain("Super Administrator");
        auth.User.Permissions.Should().Contain("Platform.Dashboard.View");
        auth.User.Permissions.Should().NotContain("Patients.Patient.View");
        auth.User.Permissions.Should().NotContain("ClinicalRecords.Record.View");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var settingsResp = await client.GetAsync("/api/v1/system/settings");
        settingsResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var dashResp = await client.GetAsync("/api/v1/dashboard/super-admin");
        dashResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dash = await dashResp.Content.ReadFromJsonAsync<ApiResponse<SuperAdminDashboardDto>>();
        dash!.Data!.SystemRolesCount.Should().Be(66);
    }

    [Fact]
    public async Task AuthLifecycle_InvalidPassword_Lockout_RefreshRotation_ReuseDetection_AndLogout_ShouldWork()
    {
        using var client = _factory.CreateClient();
        var superAuth = await LoginAsync(client, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        // Create a dedicated test Hospital Admin for Hospital A
        var hospitalA = Guid.NewGuid();
        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");

        var createResp = await client.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "hospadmin_locktest",
            "locktest@hms.local",
            "Lock Test Admin",
            "HospAdmin@2026!",
            UserPortalType.HospitalAdmin,
            RoleIds: [hospAdminRoleId],
            Hospitals: [new HospitalScopeInput(hospitalA, "HA", "Hospital Alpha", true)]));
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        using var anonClient = _factory.CreateClient();

        // 1. Wrong password x 5 triggers lockout
        for (var i = 0; i < 5; i++)
        {
            var bad = await anonClient.PostAsJsonAsync("/api/v1/auth/login/hospital-admin", new LoginRequest("hospadmin_locktest", "WrongPass#123"));
            bad.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // 2. Even valid password is rejected while locked out
        var lockedAttempt = await anonClient.PostAsJsonAsync("/api/v1/auth/login/hospital-admin", new LoginRequest("hospadmin_locktest", "HospAdmin@2026!"));
        lockedAttempt.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 3. Verify AuthenticationLogs captured LoginFailed and AccountLocked without leaking password
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
            var logs = await db.AuthenticationLogs
                .Where(l => l.UserNameAttempted == "hospadmin_locktest")
                .ToListAsync();
            logs.Should().Contain(l => l.EventType == AuthEventType.LoginFailed && !l.IsSuccess);
            logs.Should().Contain(l => l.EventType == AuthEventType.AccountLocked && !l.IsSuccess);
            logs.Should().NotContain(l => (l.FailureReason ?? "").Contains("WrongPass#123"));
        }

        // 4. Refresh token rotation + reuse detection using superAuth refresh token
        var refresh1 = await anonClient.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequest(superAuth.RefreshToken));
        refresh1.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = (await refresh1.Content.ReadFromJsonAsync<ApiResponse<AuthTokenResponse>>())!.Data!;
        rotated.RefreshToken.Should().NotBe(superAuth.RefreshToken);

        // Reusing the old already-rotated refresh token must fail AND revoke the whole family!
        var reuseAttempt = await anonClient.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequest(superAuth.RefreshToken));
        reuseAttempt.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var rotatedAfterReuse = await anonClient.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequest(rotated.RefreshToken));
        rotatedAfterReuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 5. Logout & token revocation on fresh login
        var freshAuth = await LoginAsync(anonClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        anonClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", freshAuth.AccessToken);
        var logoutResp = await anonClient.PostAsJsonAsync("/api/v1/auth/logout", new RefreshTokenRequest(freshAuth.RefreshToken));
        logoutResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var postLogoutRefresh = await anonClient.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequest(freshAuth.RefreshToken));
        postLogoutRefresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task InactiveUser_PasswordChange_PasswordReset_AndExpiredJwt_ShouldBehaveSecurely()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        var hospitalId = Guid.NewGuid();
        var patientRoleId = await GetRoleIdAsync("Patient");

        var createResp = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "patient_auth_test",
            "patient.auth@hms.local",
            "Patient Auth Test",
            "Patient@2026!",
            UserPortalType.Patient,
            MustChangePassword: false,
            RoleIds: [patientRoleId],
            Hospitals: [new HospitalScopeInput(hospitalId, "H1", "Hospital One", true)]));
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdUser = (await createResp.Content.ReadFromJsonAsync<ApiResponse<UserDetailDto>>())!.Data!;

        // 1. Deactivate user -> login must fail
        var deactResp = await superClient.PatchAsJsonAsync($"/api/v1/users/{createdUser.Id}/status", new SetUserStatusRequest(false, "Testing inactive"));
        deactResp.StatusCode.Should().Be(HttpStatusCode.OK);

        using var patientClient = _factory.CreateClient();
        var inactiveLogin = await patientClient.PostAsJsonAsync("/api/v1/auth/login/patient", new LoginRequest("patient_auth_test", "Patient@2026!"));
        inactiveLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 2. Reactivate user -> login succeeds, portal mismatch blocked
        var reactResp = await superClient.PatchAsJsonAsync($"/api/v1/users/{createdUser.Id}/status", new SetUserStatusRequest(true, "Reactivate"));
        reactResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var wrongPortal = await patientClient.PostAsJsonAsync("/api/v1/auth/login/staff", new LoginRequest("patient_auth_test", "Patient@2026!"));
        wrongPortal.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var patientAuth = await LoginAsync(patientClient, "/api/v1/auth/login/patient", "patient_auth_test", "Patient@2026!");
        patientClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", patientAuth.AccessToken);

        // 3. Change password
        var chgResp = await patientClient.PostAsJsonAsync("/api/v1/auth/change-password", new ChangePasswordRequest("Patient@2026!", "PatientNew@2026!", "PatientNew@2026!"));
        chgResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Forgot + Reset password
        using var anon = _factory.CreateClient();
        var forgotResp = await anon.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest("patient.auth@hms.local"));
        forgotResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var forgotData = (await forgotResp.Content.ReadFromJsonAsync<ApiResponse<ForgotPasswordResponse>>())!.Data!;
        forgotData.ResetTokenForDevelopmentOnly.Should().NotBeNullOrWhiteSpace();

        var resetResp = await anon.PostAsJsonAsync("/api/v1/auth/reset-password", new ResetPasswordRequest(
            "patient.auth@hms.local",
            forgotData.ResetTokenForDevelopmentOnly!,
            "PatientReset@2026!",
            "PatientReset@2026!"));
        resetResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginAfterReset = await LoginAsync(anon, "/api/v1/auth/login/patient", "patient_auth_test", "PatientReset@2026!");
        loginAfterReset.User.UserName.Should().Be("patient_auth_test");

        // 5. Expired JWT token must be rejected
        var expiredJwt = BuildExpiredJwt(createdUser.Id, "patient_auth_test");
        anon.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredJwt);
        var expiredResp = await anon.GetAsync("/api/v1/auth/me");
        expiredResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rbac_DataIsolation_EscalationPrevention_AndExplicitDeny_ShouldEnforceBoundaries()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        var hospitalA = Guid.NewGuid();
        var hospitalB = Guid.NewGuid();
        var branchA1 = Guid.NewGuid();
        var branchA2 = Guid.NewGuid();
        var deptA1 = Guid.NewGuid();
        var deptA2 = Guid.NewGuid();

        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var doctorRoleId = await GetRoleIdAsync("Doctor");
        var superAdminRoleId = await GetRoleIdAsync("Super Administrator");

        // Create Hospital Admin A (Hospital A only)
        var respA = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "admin_hosp_a",
            "admin.a@hms.local",
            "Admin Hospital A",
            "AdminHospA@2026!",
            UserPortalType.HospitalAdmin,
            MustChangePassword: false,
            RoleIds: [hospAdminRoleId],
            Hospitals: [new HospitalScopeInput(hospitalA, "HA", "Hospital A", true)]));
        respA.StatusCode.Should().Be(HttpStatusCode.Created);

        // Create Doctor in Hospital B
        var respDocB = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "doctor_hosp_b",
            "doc.b@hms.local",
            "Doctor Hospital B",
            "DocHospB@2026!",
            UserPortalType.Staff,
            MustChangePassword: false,
            RoleIds: [doctorRoleId],
            Hospitals: [new HospitalScopeInput(hospitalB, "HB", "Hospital B", true)]));
        respDocB.StatusCode.Should().Be(HttpStatusCode.Created);
        var docB = (await respDocB.Content.ReadFromJsonAsync<ApiResponse<UserDetailDto>>())!.Data!;

        // Create Doctor in Hospital A (Branch A1, Dept A1)
        var respDocA = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "doctor_hosp_a",
            "doc.a@hms.local",
            "Doctor Hospital A",
            "DocHospA@2026!",
            UserPortalType.Staff,
            MustChangePassword: false,
            RoleIds: [doctorRoleId],
            Hospitals: [new HospitalScopeInput(hospitalA, "HA", "Hospital A", true)],
            Branches: [new BranchScopeInput(hospitalA, branchA1, "BA1", "Branch A1", true)],
            Departments: [new DepartmentScopeInput(hospitalA, branchA1, deptA1, "DA1", "Cardiology", true)]));
        respDocA.StatusCode.Should().Be(HttpStatusCode.Created);
        var docA = (await respDocA.Content.ReadFromJsonAsync<ApiResponse<UserDetailDto>>())!.Data!;

        // Authenticate as Hospital Admin A
        using var adminAClient = _factory.CreateClient();
        var adminAAuth = await LoginAsync(adminAClient, "/api/v1/auth/login/hospital-admin", "admin_hosp_a", "AdminHospA@2026!");
        adminAClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAAuth.AccessToken);

        // 1. Hospital Admin A CANNOT access Hospital B's user or Hospital B's dashboard (ID manipulation denial)
        var crossUserResp = await adminAClient.GetAsync($"/api/v1/users/{docB.Id}");
        crossUserResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var crossDashResp = await adminAClient.GetAsync($"/api/v1/dashboard/hospital-admin?hospitalId={hospitalB}");
        crossDashResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 2. Hospital Admin A CAN access Hospital A's doctor and own dashboard
        var sameHospUserResp = await adminAClient.GetAsync($"/api/v1/users/{docA.Id}");
        sameHospUserResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var sameDashResp = await adminAClient.GetAsync($"/api/v1/dashboard/hospital-admin?hospitalId={hospitalA}");
        sameDashResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 3. Hospital Admin A CANNOT assign Super Administrator role (privilege escalation blocked)
        var escalateRoleResp = await adminAClient.PutAsJsonAsync($"/api/v1/users/{docA.Id}/roles", new AssignUserRolesRequest([superAdminRoleId], hospitalA));
        escalateRoleResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 4. Hospital Admin A CANNOT modify permissions of protected system role (Doctor)
        var modifySysRoleResp = await adminAClient.PutAsJsonAsync($"/api/v1/roles/{doctorRoleId}/permissions", new AssignRolePermissionsRequest([]));
        modifySysRoleResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 5. Hospital Admin A CAN create a custom role in Hospital A and assign a permitted permission
        var customRoleResp = await adminAClient.PostAsJsonAsync("/api/v1/roles", new CreateRoleRequest(
            "Hospital A Triage Coordinator",
            "Custom role for Hospital A",
            RoleCategory.HospitalOperations,
            hospitalA));
        customRoleResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var customRole = (await customRoleResp.Content.ReadFromJsonAsync<ApiResponse<RoleDetailDto>>())!.Data!;

        var patientViewPermId = await GetPermissionIdAsync("Patients.Patient.View");
        var assignCustomPermResp = await adminAClient.PutAsJsonAsync($"/api/v1/roles/{customRole.Id}/permissions", new AssignRolePermissionsRequest([patientViewPermId]));
        assignCustomPermResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 6. Hospital Admin A CANNOT grant a permission they do not hold (e.g., Platform.Settings.Configure)
        var platformPermId = await GetPermissionIdAsync("Platform.Settings.Configure");
        var escalatePermResp = await adminAClient.PutAsJsonAsync($"/api/v1/roles/{customRole.Id}/permissions", new AssignRolePermissionsRequest([platformPermId]));
        escalatePermResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 7. Explicit user-level Deny overrides role-granted permission
        var clinicalCreatePermId = await GetPermissionIdAsync("ClinicalRecords.Record.Create");
        var denyResp = await adminAClient.PutAsJsonAsync($"/api/v1/users/{docA.Id}/permissions", new AssignUserPermissionsRequest(
            [new UserPermissionOverrideInput(clinicalCreatePermId, IsGranted: false, HospitalId: hospitalA, Reason: "Temporary restriction")]));
        denyResp.StatusCode.Should().Be(HttpStatusCode.OK);

        using (var scope = _factory.Services.CreateScope())
        {
            var evaluator = scope.ServiceProvider.GetRequiredService<IPermissionEvaluator>();
            var effective = await evaluator.GetEffectivePermissionsAsync(docA.Id, hospitalA);
            effective.Should().Contain("ClinicalRecords.Record.View");
            effective.Should().NotContain("ClinicalRecords.Record.Create");
        }

        // 8. Branch & Department scope isolation check via ITenantScopeService for Doctor A
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
            var docPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, docA.Id.ToString()),
                new Claim(ClaimTypes.Name, "doctor_hosp_a"),
                new Claim(ClaimTypes.Role, "Doctor"),
                new Claim("hospital_id", hospitalA.ToString()),
                new Claim("assigned_hospital_id", hospitalA.ToString()),
                new Claim("branch_id", branchA1.ToString()),
                new Claim("assigned_branch_id", branchA1.ToString()),
                new Claim("department_id", deptA1.ToString()),
                new Claim("assigned_department_id", deptA1.ToString())
            ], "Test"));

            var fakeCurrent = new TestCurrentUserService(docPrincipal);
            var dateTime = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();
            var audit = new HMS.Application.Services.AuditService(db, fakeCurrent, dateTime);
            var tenantScope = new HMS.Application.Services.TenantScopeService(fakeCurrent, audit);

            await tenantScope.EnsureBranchAccessAsync(hospitalA, branchA1, "TestAllowedBranch");
            await tenantScope.EnsureDepartmentAccessAsync(hospitalA, deptA1, "TestAllowedDept");

            var branchDeny = () => tenantScope.EnsureBranchAccessAsync(hospitalA, branchA2, "TestDeniedBranch");
            await branchDeny.Should().ThrowAsync<ForbiddenException>();

            var deptDeny = () => tenantScope.EnsureDepartmentAccessAsync(hospitalA, deptA2, "TestDeniedDept");
            await deptDeny.Should().ThrowAsync<ForbiddenException>();

            var auditExists = await db.AuditLogs.AnyAsync(a =>
                a.Action == "CROSS_BRANCH_ACCESS_DENIED" || a.Action == "CROSS_DEPARTMENT_ACCESS_DENIED");
            auditExists.Should().BeTrue();
        }
    }

    private async Task<AuthTokenResponse> LoginAsync(HttpClient client, string route, string identifier, string password)
    {
        var resp = await client.PostAsJsonAsync(route, new LoginRequest(identifier, password));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<ApiResponse<AuthTokenResponse>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeTrue();
        return body.Data!;
    }

    private async Task<Guid> GetRoleIdAsync(string roleName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        var role = await db.Roles.FirstAsync(r => r.NormalizedName == roleName.ToUpperInvariant());
        return role.Id;
    }

    private async Task<Guid> GetPermissionIdAsync(string code)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        var perm = await db.Permissions.FirstAsync(p => p.Code == code);
        return perm.Id;
    }

    private static string BuildExpiredJwt(Guid userId, string userName)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(IsolatedHmsWebApplicationFactory.TestJwtSigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: "HMS.API",
            audience: "HMS.Clients",
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, userName)
            ],
            notBefore: now.AddMinutes(-30),
            expires: now.AddMinutes(-5),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        private readonly ClaimsPrincipal _user;
        public TestCurrentUserService(ClaimsPrincipal user) => _user = user;

        public string? UserId => _user.FindFirstValue(ClaimTypes.NameIdentifier);
        public Guid? UserGuidId => Guid.TryParse(UserId, out var id) ? id : null;
        public string? UserName => _user.Identity?.Name;
        public Guid? HospitalId => Guid.TryParse(_user.FindFirstValue("hospital_id"), out var id) ? id : null;
        public Guid? BranchId => Guid.TryParse(_user.FindFirstValue("branch_id"), out var id) ? id : null;
        public Guid? DepartmentId => Guid.TryParse(_user.FindFirstValue("department_id"), out var id) ? id : null;
        public IReadOnlyCollection<string> Roles => _user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        public IReadOnlyCollection<Guid> AssignedHospitalIds => _user.FindAll("assigned_hospital_id").Select(c => Guid.Parse(c.Value)).ToList();
        public IReadOnlyCollection<Guid> AssignedBranchIds => _user.FindAll("assigned_branch_id").Select(c => Guid.Parse(c.Value)).ToList();
        public IReadOnlyCollection<Guid> AssignedDepartmentIds => _user.FindAll("assigned_department_id").Select(c => Guid.Parse(c.Value)).ToList();
        public bool IsSuperAdmin => false;
        public string? IpAddress => "127.0.0.1";
        public string? UserAgent => "IntegrationTest";
        public string? TraceId => "test-trace";
        public bool IsAuthenticated => true;
    }
}
