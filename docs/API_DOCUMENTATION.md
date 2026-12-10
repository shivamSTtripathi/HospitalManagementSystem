# API Documentation & Inventory
## Enterprise Hospital Management System (HMS)

**Base Path:** `/api/v1/`  
**Format:** JSON (`application/json`)  
**Versioning:** URL segment (`v1`) via `Asp.Versioning.Mvc`  
**Authentication:** JWT Bearer (`Authorization: Bearer <token>`) with short-lived access tokens + rotating refresh tokens  
**Interactive Docs (Development):** `/swagger` (`/swagger/v1/swagger.json`)

---

## 1. Standard Response Envelope

```json
{
  "success": true,
  "message": "Operation completed successfully",
  "data": {},
  "errors": [],
  "timestamp": "2026-12-10T07:32:28Z",
  "traceId": "00-..."
}
```

---

## 2. Phase 1 Endpoints

| Method | Route | Controller | Auth / Permission | Description |
|---|---|---|---|---|
| `GET` | `/health` | Health Middleware | Public | ASP.NET Core HealthCheck report (`sqlserver-hms`) |
| `GET` | `/health/live` | Health Middleware | Public | Liveness probe |
| `GET` | `/api/v1/health` | `HealthController` | Public | Live platform status & LocalDB `HMS` diagnostics |
| `GET` | `/api/v1/system/settings` | `SystemController` | `Settings.System.View` | Paginated non-sensitive platform settings |
| `PUT` | `/api/v1/system/settings/{key}` | `SystemController` | `Settings.System.Configure` | Update editable system setting (audited) |
| `GET` | `/api/v1/system/feature-flags` | `SystemController` | `Platform.Settings.View` | List configured feature flags |

---

## 3. Phase 2 Implemented Endpoints

### Authentication (`/api/v1/auth`)
| Method | Route | Auth | Description |
|---|---|---|---|
| `POST` | `/api/v1/auth/login/super-admin` | Public (Rate-limited) | Super Admin portal JWT login (verified against DB roles) |
| `POST` | `/api/v1/auth/login/hospital-admin` | Public (Rate-limited) | Hospital Admin portal JWT login (requires active hospital assignment) |
| `POST` | `/api/v1/auth/login/staff` | Public (Rate-limited) | Hospital Staff portal JWT login |
| `POST` | `/api/v1/auth/login/patient` | Public (Rate-limited) | Patient portal JWT login |
| `POST` | `/api/v1/auth/refresh-token` | Public | Rotates refresh token and detects token reuse |
| `POST` | `/api/v1/auth/revoke-token` | `[Authorize]` | Revokes a refresh token |
| `POST` | `/api/v1/auth/logout` | `[Authorize]` | Revokes active refresh token (if supplied) and logs `Logout` |
| `POST` | `/api/v1/auth/change-password` | `[Authorize]` | Changes current user password and revokes active refresh tokens |
| `POST` | `/api/v1/auth/forgot-password` | Public (Rate-limited) | Generates password reset token |
| `POST` | `/api/v1/auth/reset-password` | Public (Rate-limited) | Completes password reset with token |
| `GET` | `/api/v1/auth/me` | `[Authorize]` | Returns current authenticated user's profile, roles, scopes, and effective permissions |

### User Management (`/api/v1/users`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/users` | `Users.User.View` | Paginated, hospital-scoped user search & filter |
| `GET` | `/api/v1/users/{id}` | `Users.User.View` | User details, roles, scopes, explicit overrides, effective permissions |
| `POST` | `/api/v1/users` | `Users.User.Create` | Create user with role and hospital/branch/dept scope assignments |
| `PUT` | `/api/v1/users/{id}` | `Users.User.Edit` | Update user profile and active/password-change flags |
| `PATCH` | `/api/v1/users/{id}/status` | `Users.User.Deactivate` | Activate or deactivate user (revokes tokens on deactivation) |
| `PUT` | `/api/v1/users/{id}/roles` | `Users.User.AssignRole` | Assign roles with escalation prevention |
| `PUT` | `/api/v1/users/{id}/permissions` | `Users.User.AssignPermission` | Set user-specific grant/deny overrides |
| `PUT` | `/api/v1/users/{id}/scopes` | `Users.User.AssignScope` | Assign hospital, branch, and department scopes |
| `POST` | `/api/v1/users/{id}/reset-password` | `Users.User.ResetPassword` | Administrative password reset |

### Roles & Permissions (`/api/v1/roles`, `/api/v1/permissions`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/roles` | `Roles.Role.View` | Paginated role listing |
| `GET` | `/api/v1/roles/{id}` | `Roles.Role.View` | Role details & assigned permissions |
| `POST` | `/api/v1/roles` | `Roles.Role.Create` | Create custom role (system role names reserved) |
| `PUT` | `/api/v1/roles/{id}` | `Roles.Role.Edit` | Edit custom role (protected system roles blocked) |
| `DELETE` | `/api/v1/roles/{id}` | `Roles.Role.Delete` | Delete unused custom role (system roles blocked) |
| `PUT` | `/api/v1/roles/{id}/permissions` | `Permissions.Permission.Manage` (+ `Roles.SystemRole.Manage` for system roles) | Assign/remove role permissions with escalation protection |
| `GET` | `/api/v1/permissions` | `Permissions.Permission.View` | Module-grouped permission catalog |
| `GET` | `/api/v1/permissions/matrix` | `Permissions.Permission.View` | Role-permission matrix payload |

### Audit Logs & Dashboards (`/api/v1/audit-logs`, `/api/v1/dashboard`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/audit-logs` | `AuditLogs.AuditLog.View` | Searchable, hospital-scoped immutable audit logs |
| `GET` | `/api/v1/audit-logs/authentication` | `AuditLogs.AuthLog.View` | Searchable authentication & token lifecycle logs |
| `GET` | `/api/v1/dashboard/super-admin` | `Platform.Dashboard.View` | Real DB telemetry for Super Admin |
| `GET` | `/api/v1/dashboard/hospital-admin` | `Dashboard.HospitalAdmin.View` | Real DB telemetry scoped to assigned hospital |
| `GET` | `/api/v1/dashboard/staff` | `Dashboard.Staff.View` | Staff roles, scopes, effective permissions, and login history |
| `GET` | `/api/v1/dashboard/patient` | `Dashboard.Patient.View` | Patient self-service permissions and login history |

---

## 4. Phase 3 Endpoints — Hospital Foundation

### Hospitals & Branches (`/api/v1/hospitals`, `/api/v1/branches`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/hospitals` | `Hospitals.Hospital.View` | Paginated, hospital-scoped hospital list |
| `GET` | `/api/v1/hospitals/{id}` | `Hospitals.Hospital.View` | Hospital details & branches |
| `POST` | `/api/v1/hospitals` | `Hospitals.Hospital.Create` | Register new hospital (platform-scoped) |
| `PUT` | `/api/v1/hospitals/{id}` | `Hospitals.Hospital.Edit` | Update hospital profile & timezone/locale |
| `PATCH` | `/api/v1/hospitals/{id}/status` | `Hospitals.Hospital.Manage` | Activate or deactivate hospital |
| `GET` | `/api/v1/branches` | `Branches.Branch.View` | Paginated, hospital/branch-scoped list |
| `GET` | `/api/v1/branches/{id}` | `Branches.Branch.View` | Branch profile details |
| `POST` | `/api/v1/branches` | `Branches.Branch.Create` | Create branch under authorized hospital |
| `PUT` | `/api/v1/branches/{id}` | `Branches.Branch.Edit` | Update branch details |
| `PATCH` | `/api/v1/branches/{id}/status` | `Branches.Branch.Manage` | Activate or deactivate branch |

### Departments, Doctors, Staff (`/api/v1/departments`, `/api/v1/doctors`, `/api/v1/staff`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/departments` | `Departments.Department.View` | Scoped department directory |
| `GET` | `/api/v1/departments/{id}` | `Departments.Department.View` | Department details |
| `POST` | `/api/v1/departments` | `Departments.Department.Create` | Create department under hospital/branch |
| `PUT` | `/api/v1/departments/{id}` | `Departments.Department.Edit` | Update department |
| `PATCH` | `/api/v1/departments/{id}/status` | `Departments.Department.Manage` | Activate or deactivate department |
| `GET` | `/api/v1/doctors` | `Doctors.Doctor.View` | Scoped doctor directory & filter |
| `GET` | `/api/v1/doctors/{id}` | `Doctors.Doctor.View` | Doctor profile & department mappings |
| `POST` | `/api/v1/doctors` | `Doctors.Doctor.Create` | Register doctor & assign departments |
| `PUT` | `/api/v1/doctors/{id}` | `Doctors.Doctor.Edit` | Update doctor profile & department mappings |
| `PATCH` | `/api/v1/doctors/{id}/status` | `Doctors.Doctor.Manage` | Activate or deactivate doctor |
| `GET` | `/api/v1/staff` | `Staff.Staff.View` | Scoped hospital staff list |
| `GET` | `/api/v1/staff/{id}` | `Staff.Staff.View` | Staff profile & optional linked user |
| `POST` | `/api/v1/staff` | `Staff.Staff.Create` | Register staff member |
| `PUT` | `/api/v1/staff/{id}` | `Staff.Staff.Edit` | Update staff profile |
| `PATCH` | `/api/v1/staff/{id}/status` | `Staff.Staff.Manage` | Activate or deactivate staff |

### Patients & Master Data (`/api/v1/patients`, `/api/v1/master-data`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/patients` | `Patients.Patient.View` | Paginated search by MRN, contact, name, or type |
| `GET` | `/api/v1/patients/{id}` | `Patients.Patient.View` | Patient profile, addresses & emergency contacts |
| `GET` | `/api/v1/patients/duplicates/check` | `Patients.Patient.Create` | Check potential duplicate matches before registration |
| `POST` | `/api/v1/patients` | `Patients.Patient.Create` | Register patient with transactional MRN & duplicate review flagging |
| `PUT` | `/api/v1/patients/{id}` | `Patients.Patient.Edit` | Update patient demographic & contact records |
| `PATCH` | `/api/v1/patients/{id}/status` | `Patients.Patient.Manage` | Activate or deactivate patient profile |
| `GET` | `/api/v1/patients/duplicates` | `Patients.Patient.Manage` | List duplicate review queue |
| `POST` | `/api/v1/patients/duplicates/{reviewId}/resolve` | `Patients.Patient.Manage` | Record authorized duplicate resolution decision |
| `GET` | `/api/v1/master-data/categories` | `MasterData.MasterData.View` | List configurable master data categories |
| `GET` | `/api/v1/master-data/values` | `MasterData.MasterData.View` | Search & filter lookup values |
| `POST` | `/api/v1/master-data/values` | `MasterData.MasterData.Manage` | Create configurable lookup value |
| `PUT` | `/api/v1/master-data/values/{id}` | `MasterData.MasterData.Manage` | Update lookup value |
| `DELETE` | `/api/v1/master-data/values/{id}` | `MasterData.MasterData.Manage` | Delete/deactivate unreferenced lookup value |

---

## 5. Phase 4 Endpoints — OPD & Appointments

### Doctor Availability & Slot Calculation (`/api/v1/doctor-availability`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/doctor-availability` | `Doctors.Availability.View` | List weekly branch consultation schedules |
| `POST` | `/api/v1/doctor-availability` | `Doctors.Availability.Manage` | Create weekly schedule with break & slot duration (blocks overlaps) |
| `PUT` | `/api/v1/doctor-availability/{id}` | `Doctors.Availability.Manage` | Update schedule hours/break/status |
| `DELETE` | `/api/v1/doctor-availability/{id}` | `Doctors.Availability.Manage` | Soft-delete weekly availability rule |
| `GET` | `/api/v1/doctor-availability/unavailable` | `Doctors.Availability.View` | List leave/holiday/unavailable UTC periods converted to hospital local time |
| `POST` | `/api/v1/doctor-availability/unavailable` | `Doctors.Availability.Manage` | Record leave/holiday block (rejects overlaps) |
| `DELETE` | `/api/v1/doctor-availability/unavailable/{id}` | `Doctors.Availability.Manage` | Remove unavailable period |
| `GET` | `/api/v1/doctor-availability/slots` | `Doctors.Availability.View` | Calculate discrete real-time slots marking breaks, leave, and existing bookings |

### Appointments (`/api/v1/appointments`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/appointments` | `Appointments.Appointment.View` | Paginated search by date range, doctor, dept, branch, patient, status |
| `GET` | `/api/v1/appointments/{id}` | `Appointments.Appointment.View` | Full appointment details, audit status history & linked OPD registration |
| `POST` | `/api/v1/appointments` | `Appointments.Appointment.Create` | Transactional booking enforcing availability, breaks, leave & concurrency guards |
| `PUT` | `/api/v1/appointments/{id}` | `Appointments.Appointment.Edit` | Update type/mode/reason/notes for active appointment |
| `POST` | `/api/v1/appointments/{id}/confirm` | `Appointments.Appointment.Confirm` | Transition `Scheduled` → `Confirmed` |
| `POST` | `/api/v1/appointments/{id}/arrive` | `Appointments.Appointment.Confirm` | Transition `Scheduled`/`Confirmed` → `Arrived` |
| `POST` | `/api/v1/appointments/{id}/no-show` | `Appointments.Appointment.Confirm` | Transition eligible appointment → `NoShow` |
| `POST` | `/api/v1/appointments/{id}/cancel` | `Appointments.Appointment.Cancel` | Cancel appointment with mandatory reason & status history |
| `POST` | `/api/v1/appointments/{id}/reschedule` | `Appointments.Appointment.Reschedule` | Atomically cancel prior slot & create linked replacement without overwriting |

### OPD Registration & Queue Management (`/api/v1/opd`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/opd/registrations` | `OPD.OPDRegistration.View` | Paginated OPD visit registrations |
| `GET` | `/api/v1/opd/registrations/{id}` | `OPD.OPDRegistration.View` | OPD registration details with queue & consultation links |
| `POST` | `/api/v1/opd/registrations` | `OPD.OPDRegistration.Create` | Check-in appointment or walk-in visit with atomic token generation |
| `GET` | `/api/v1/opd/queue` | `OPD.Queue.View` | Daily doctor/department/branch queue sorted by priority & token |
| `GET` | `/api/v1/opd/queue/{queueId}/history` | `OPD.Queue.View` | Chronological status transition history for a queue token |
| `POST` | `/api/v1/opd/queue/call-next` | `OPD.Queue.Manage` | Atomically call next `Waiting` patient (`Waiting` → `Called`) + SignalR broadcast |
| `POST` | `/api/v1/opd/queue/{queueId}/start-consultation` | `OPD.Queue.Manage` | Move token → `InConsultation` and update OPD/Appointment statuses |
| `POST` | `/api/v1/opd/queue/{queueId}/skip` | `OPD.Queue.Manage` | Mark waiting/called patient as `Skipped` |
| `POST` | `/api/v1/opd/queue/{queueId}/requeue` | `OPD.Queue.Manage` | Requeue `Skipped` patient back to `Waiting` |
| `POST` | `/api/v1/opd/queue/{queueId}/cancel` | `OPD.Queue.Manage` | Cancel token and linked OPD registration |

### OPD Consultations (`/api/v1/consultations`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/consultations` | `OPD.Consultation.View` | Scoped, paginated clinical consultation list |
| `GET` | `/api/v1/consultations/{id}` | `OPD.Consultation.View` | Consultation record with vitals |
| `GET` | `/api/v1/consultations/patient/{patientId}/history` | `OPD.Consultation.View` | Chronological outpatient consultation history for patient |
| `POST` | `/api/v1/consultations` | `OPD.Consultation.Create` | Open consultation draft from OPD registration + capture initial vitals |
| `PUT` | `/api/v1/consultations/{id}` | `OPD.Consultation.Edit` | Update draft clinical notes and vitals (`409` if already completed) |
| `POST` | `/api/v1/consultations/{id}/complete` | `OPD.Consultation.Complete` | Finalize & lock consultation; auto-completes OPD, queue, and appointment |
