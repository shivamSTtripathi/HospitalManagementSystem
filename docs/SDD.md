# Software Design Document (SDD)
## Enterprise Hospital Management System (HMS)

**Document Version:** 9.0  
**Phase:** Phase 9 Completed — OT, Blood Bank, HR/Payroll, Ambulance, Maintenance, Telemedicine & Patient Portal  
**Architecture Style:** Modular Monolith with Clean Architecture

---

## 1. Architectural Overview

The HMS solution follows a strict **Clean Architecture** layered as a **Modular Monolith**:
- **`HMS.Domain`**: Entities spanning Phases 1–9 (Identity, Organization, Patients, OPD, Clinical EMR/IPD/Emergency, Diagnostics, Pharmacy/Inventory, Billing/Insurance/Accounts, Operation Theatre, Blood Bank, HR/Payroll, Ambulance, Maintenance/Waste, Telemedicine & Patient Feedback), Enums, Domain Exceptions, System Role (`66`) & Permission (`197`) Catalogs.
- **`HMS.Application`**: Service interfaces (`ITransactionExecutor`, `INumberSequenceService`, Phase 3–8 services, Phase 9 `IOperationTheatreService`, `IBloodBankService`, `IHrPayrollService`, `IFacilityOperationsService`, `ITelemedicineProviderAdapter`, `ITelemedicineAndPortalService`), DTOs, FluentValidation validators, and Application services.
- **`HMS.Infrastructure`**: `HmsDbContext`, EF Core configurations & migrations (9 migrations / 116 tables), `NumberSequenceService` using SQL `WITH (UPDLOCK, HOLDLOCK)` inside serializable transactions, `HmsTransactionExecutor`, `DefaultPacsDicomAdapter`, `DefaultTelemedicineProviderAdapter`, idempotent seeders (`PlatformFoundationSeeder`, `RbacSeeder`, `MasterDataSeeder`), JWT/Cookie Auth, RBAC policy handlers.
- **`HMS.API`**: Versioned REST APIs (`/api/v1/...`), JWT Bearer authentication (`ClockSkew = Zero`), rate limiting, Swagger/OpenAPI v1 (`799,858` bytes), centralized exception handling, and `--provision-super-admin` CLI setup.
- **`HMS.Web`**: ASP.NET Core MVC with secure HTTP-only cookie auth, 4 dedicated portal logins & dashboards, Phase 3–8 workspaces, plus Phase 9 OT, Blood Bank, HR/Payroll, Ambulance/Maintenance, Telemedicine, and Patient Health Portal UIs.
- **`HMS.Tests`**: Isolated LocalDB integration test collection (`HmsIntegrationCollection` -> `HMS_Test_*`) + fast unit tests (`47/47` total passing).

---

## 2. Authentication & Authorization Architecture (Phase 2)

### 2.1 Dual-Surface Authentication Flow
1. **API (`HMS.API`)**: Clients authenticate against portal-specific endpoints (`/api/v1/auth/login/{super-admin|hospital-admin|staff|patient}`). Credentials are verified via `UserManager<AppUser>` with lockout enabled (5 failed attempts -> 15-minute lockout). The server loads actual DB roles and `UserHospitalAssignments`, validates portal eligibility, issues a short-lived signed HMAC-SHA256 JWT (15 minutes) plus a 64-byte rotating refresh token whose SHA-256 hash is stored in `RefreshTokens`.
2. **Refresh Token Rotation & Reuse Detection**: Presenting an active refresh token revokes it (`ReplacedByTokenHash`) and issues a fresh token in the same `FamilyId`. Presenting an already-revoked token triggers reuse detection, revoking the entire token family and logging `TokenReuseDetected`.
3. **MVC (`HMS.Web`)**: Portal logins verify credentials through the exact same `IAuthService.ValidateCookieLoginAsync`, construct a `ClaimsPrincipal` solely from DB roles and scope assignments, and issue an HTTP-only `HMS.Auth` cookie protected by `[ValidateAntiForgeryToken]` on every state-changing POST.

### 2.2 Policy & Permission Authorization Flow
- Every protected endpoint and MVC action uses `[HasPermission("Module.Resource.Action")]`.
- `PermissionPolicyProvider` dynamically builds policies prefixed with `HMS_PERM:`.
- `PermissionAuthorizationHandler` invokes `IPermissionEvaluator.HasPermissionAsync(...)` against SQL Server (`UserRoles -> RolePermissions` + `UserPermissions` grants/denies) on every request, ensuring deactivated users or revoked permissions take effect immediately.

### 2.3 Hospital, Branch & Department Isolation
- `CurrentUserService` extracts `hospital_id`, `assigned_hospital_id`, `branch_id`, `assigned_branch_id`, `department_id`, `assigned_department_id`, and `is_super_admin` from the verified principal.
- `ITenantScopeService` validates hospital/branch/department membership and audits `CROSS_HOSPITAL_ACCESS_DENIED`, `CROSS_BRANCH_ACCESS_DENIED`, and `CROSS_DEPARTMENT_ACCESS_DENIED` on violation.

### 2.4 Initial Super Administrator Provisioning
- No Super Administrator account or password is ever hardcoded or auto-seeded.
- Provisioning runs exclusively via `dotnet run --project src\HMS.API -- --provision-super-admin` (interactive masked prompt or `HMS_INIT_SUPERADMIN_*` environment variables).
- `SuperAdminProvisioningService` checks `UserRoles` for any existing `Super Administrator`; if one exists, provisioning is permanently rejected (`409 Conflict` + `SUPER_ADMIN_PROVISION_BLOCKED` audit entry).
