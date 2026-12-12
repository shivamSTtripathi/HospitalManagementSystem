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

---

## 6. Phase 5 Endpoints — Clinical EMR, e-Prescriptions, Wards/Beds, IPD Admissions, Nursing & Emergency (`37` Swagger Paths)

### Clinical EMR & Patient Allergies (`/api/v1/clinical-emr`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/clinical-emr/patients/{patientId}/allergies` | `ClinicalRecords.Allergy.View` | List documented allergies for a patient |
| `POST` | `/api/v1/clinical-emr/allergies` | `ClinicalRecords.Allergy.Manage` | Document drug/food/environmental allergy with severity |
| `DELETE` | `/api/v1/clinical-emr/allergies/{id}` | `ClinicalRecords.Allergy.Manage` | Deactivate an allergy record |
| `GET` | `/api/v1/clinical-emr/records` | `ClinicalRecords.Record.View` | Scoped, paginated EMR clinical records |
| `GET` | `/api/v1/clinical-emr/records/{id}` | `ClinicalRecords.Record.View` | Full EMR document with immutable `Versions` timeline (`v1..vN`) |
| `POST` | `/api/v1/clinical-emr/records` | `ClinicalRecords.Record.Create` | Create Draft EMR record (`v1` snapshot) |
| `PUT` | `/api/v1/clinical-emr/records/{id}` | `ClinicalRecords.Record.Edit` | Update Draft EMR record (`409` if already `Signed`/`Locked`/`Amended`) |
| `POST` | `/api/v1/clinical-emr/records/{id}/sign` | `ClinicalRecords.Record.Sign` | Sign and lock EMR (`Signed` status + timestamped snapshot) |
| `POST` | `/api/v1/clinical-emr/records/{id}/amend` | `ClinicalRecords.Record.Amend` | Record audited amendment (`Amended`) preserving prior immutable versions |

### Electronic Prescriptions (`/api/v1/prescriptions`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/prescriptions` | `Prescriptions.Prescription.View` | Scoped, paginated prescription list |
| `GET` | `/api/v1/prescriptions/{id}` | `Prescriptions.Prescription.View` | Prescription details and medication line items |
| `POST` | `/api/v1/prescriptions` | `Prescriptions.Prescription.Create` | Create e-Rx; server blocks (`409`) conflicting active allergies without explicit acknowledgment |
| `POST` | `/api/v1/prescriptions/{id}/approve` | `Prescriptions.Prescription.Approve` | Clinician sign-off approving Draft prescription |
| `POST` | `/api/v1/prescriptions/{id}/cancel` | `Prescriptions.Prescription.Create` | Cancel un-dispensed prescription |

### Wards, Rooms & Beds (`/api/v1/wards-beds`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/wards-beds/wards` | `Wards.Ward.View` | List wards with total, available & occupied bed counts |
| `POST` | `/api/v1/wards-beds/wards` | `Wards.Ward.Manage` | Create ward scoped to hospital, branch & optional department |
| `GET` | `/api/v1/wards-beds/rooms` | `Wards.Ward.View` | List rooms per hospital/ward |
| `POST` | `/api/v1/wards-beds/rooms` | `Wards.Ward.Manage` | Create room within a ward |
| `GET` | `/api/v1/wards-beds/beds` | `Beds.Bed.View` | Live bed inventory filtered by ward/branch/status |
| `POST` | `/api/v1/wards-beds/beds` | `Beds.Bed.Manage` | Create bed within ward/room |
| `PUT` | `/api/v1/wards-beds/beds/{bedId}/status` | `Beds.Bed.Manage` | Transition non-occupied bed status (`Available`, `Cleaning`, `Maintenance`, `Blocked`) |

### Inpatient (IPD) Admissions & Multi-Clearance Discharge (`/api/v1/admissions`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/admissions` | `IPD.Admission.View` | Scoped, paginated IPD admission census |
| `GET` | `/api/v1/admissions/{id}` | `IPD.Admission.View` | Admission detail with `BedAssignments`, `ProgressNotes`, and `DischargeSummary` |
| `POST` | `/api/v1/admissions` | `IPD.Admission.Create` | Register IPD admission (guards duplicate active inpatient admission; optional atomic bed allocation) |
| `POST` | `/api/v1/admissions/{id}/approve` | `IPD.Admission.Approve` | Approve requested admission |
| `POST` | `/api/v1/admissions/{admissionId}/bed-allocation` | `Beds.Bed.Allocate` | Transaction-safe bed allocation or transfer (releases prior bed to `Cleaning`) |
| `POST` | `/api/v1/admissions/{admissionId}/progress-notes` | `ClinicalRecords.Record.Create` | Record daily inpatient round/progress note |
| `POST` | `/api/v1/admissions/{admissionId}/discharge/plan` | `IPD.Admission.Discharge` | Initiate `DischargeSummary` & mark `DischargePlanned` |
| `POST` | `/api/v1/admissions/{admissionId}/discharge/clearances/doctor` | `IPD.DischargeClearance.Doctor` | Grant physician discharge clearance |
| `POST` | `/api/v1/admissions/{admissionId}/discharge/clearances/nursing` | `IPD.DischargeClearance.Nursing` | Grant nursing discharge clearance |
| `POST` | `/api/v1/admissions/{admissionId}/discharge/clearances/pharmacy` | `IPD.DischargeClearance.Pharmacy` | Grant pharmacy discharge clearance |
| `POST` | `/api/v1/admissions/{admissionId}/discharge/clearances/billing` | `IPD.DischargeClearance.Billing` | Grant billing discharge clearance |
| `POST` | `/api/v1/admissions/{admissionId}/discharge/finalize` | `IPD.Admission.Discharge` | Enforce all 4 clearances (`409` if any pending), finalize summary, discharge patient, release bed to `Cleaning` |

### Inpatient Nursing & MAR (`/api/v1/nursing`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/nursing/admissions/{admissionId}/assignments` | `Nursing.Care.View` | List shift nursing assignments for an admission |
| `POST` | `/api/v1/nursing/admissions/{admissionId}/assignments` | `Nursing.Assignment.Manage` | Assign nurse & shift to inpatient admission |
| `GET` | `/api/v1/nursing/admissions/{admissionId}/vitals` | `Nursing.Care.View` | List nursing vital signs, intake/output & pain scores |
| `POST` | `/api/v1/nursing/admissions/{admissionId}/vitals` | `Nursing.Care.Record` | Record inpatient nursing vitals & intake/output |
| `GET` | `/api/v1/nursing/admissions/{admissionId}/notes` | `Nursing.Care.View` | List nursing care & observation notes |
| `POST` | `/api/v1/nursing/admissions/{admissionId}/notes` | `Nursing.Care.Record` | Record nursing care observation/handover note |
| `GET` | `/api/v1/nursing/admissions/{admissionId}/mar` | `Nursing.Care.View` | List Medication Administration Record (MAR) doses |
| `POST` | `/api/v1/nursing/admissions/{admissionId}/mar` | `Nursing.MAR.Administer` | Schedule MAR medication dose for inpatient admission |
| `POST` | `/api/v1/nursing/mar/{marId}/execute` | `Nursing.MAR.Administer` | Record MAR execution (`Administered`, `Held`, `Refused`, `Missed`) |

### Emergency Department & Triage (`/api/v1/emergency`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/emergency` | `Emergency.Case.View` | Scoped triage board sorted by acuity (`ResuscitationRed` -> `NonUrgentBlue`) |
| `GET` | `/api/v1/emergency/{id}` | `Emergency.Case.View` | Emergency case details with triage assessment history |
| `POST` | `/api/v1/emergency` | `Emergency.Case.Register` | Register emergency arrival with arrival mode and triage level |
| `POST` | `/api/v1/emergency/{emergencyCaseId}/triage` | `Emergency.Triage.Record` | Record triage vitals, AVPU consciousness, allergies & acuity upgrade |
| `POST` | `/api/v1/emergency/{emergencyCaseId}/treatment` | `Emergency.Treatment.Manage` | Update assigned doctor/nurse and stabilization notes |
| `POST` | `/api/v1/emergency/{emergencyCaseId}/admit-to-ipd` | `Emergency.Treatment.Manage` | Atomically convert emergency case into IPD `Admission` with optional bed allocation |
| `POST` | `/api/v1/emergency/{emergencyCaseId}/close` | `Emergency.Case.Close` | Close emergency case (`Discharged` or `ReferredOut`) |

---

## 7. Phase 6 Endpoints — Diagnostics: Laboratory (LIS) & Radiology (RIS) (`21` Swagger Paths)

### Laboratory Information System (`/api/v1/Lab`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/Lab/tests` | `Laboratory.TestMaster.View` | List hospital lab test catalog with ranges & critical bounds |
| `POST` | `/api/v1/Lab/tests` | `Laboratory.TestMaster.Manage` | Configure lab test assay, sample container, pricing & critical limits |
| `GET` | `/api/v1/Lab/profiles` | `Laboratory.TestMaster.View` | List multi-test diagnostic panels/profiles |
| `POST` | `/api/v1/Lab/profiles` | `Laboratory.TestMaster.Manage` | Create diagnostic test profile mapping multiple `LabTestMaster` assays |
| `GET` | `/api/v1/Lab/dashboard` | `Laboratory.Order.View` | Real-time LIS metrics (pending collection, processing, awaiting verify, approved, open critical alerts) |
| `GET` | `/api/v1/Lab/orders` | `Laboratory.Order.View` | Scoped, paginated LIS orders sorted by STAT/Urgent/Routine priority |
| `GET` | `/api/v1/Lab/orders/{id}` | `Laboratory.Order.View` | Full order with barcoded items, verification stamps & critical alerts |
| `POST` | `/api/v1/Lab/orders` | `Laboratory.Order.Create` | Create lab order expanding selected individual tests & panels |
| `POST` | `/api/v1/Lab/orders/{orderId}/collect-samples` | `Laboratory.Sample.Collect` | Collect pending/rejected specimens & generate unique `SMP-` barcodes |
| `POST` | `/api/v1/Lab/items/{orderItemId}/reject-sample` | `Laboratory.Sample.Collect` | Record specimen rejection reason requiring re-collection |
| `POST` | `/api/v1/Lab/items/{orderItemId}/enter-result` | `Laboratory.Result.Process` | Record numeric/qualitative result; auto-evaluates `AbnormalFlag` & triggers `LabCriticalAlert` on critical bounds |
| `POST` | `/api/v1/Lab/items/{orderItemId}/verify` | `Laboratory.Result.Verify` | Pathologist/Lab Manager verification gate (`Entered` -> `Verified`) |
| `POST` | `/api/v1/Lab/items/{orderItemId}/approve` | `Laboratory.Result.Approve` | Final approval locking result (`409` if unverified) |
| `GET` | `/api/v1/Lab/critical-alerts` | `Laboratory.Order.View` | List triggered critical laboratory value alerts |
| `POST` | `/api/v1/Lab/critical-alerts/{alertId}/acknowledge` | `Laboratory.CriticalAlert.Acknowledge` | Acknowledge critical alert with clinical notes & audit trail |
| `GET` | `/api/v1/Lab/patients/{patientId}/history` | `Laboratory.Order.View` | Longitudinal approved laboratory result comparison for a patient |

### Radiology Information System & PACS (`/api/v1/Radiology`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/Radiology/services` | `Radiology.Service.View` | List configured modalities & radiology imaging procedures |
| `POST` | `/api/v1/Radiology/services` | `Radiology.Service.Manage` | Configure radiology procedure, modality, contrast & turnaround estimate |
| `GET` | `/api/v1/Radiology/orders` | `Radiology.Order.View` | Scoped, paginated imaging worklist filtered by modality, status & priority |
| `GET` | `/api/v1/Radiology/orders/{id}` | `Radiology.Order.View` | Order details with accession number, DICOM `StudyInstanceUid`, PACS link & report |
| `POST` | `/api/v1/Radiology/orders` | `Radiology.Order.Create` | Create radiology imaging order generating `RAD-` order & `ACC-` accession numbers |
| `POST` | `/api/v1/Radiology/orders/{orderId}/schedule` | `Radiology.Order.Schedule` | Schedule imaging study slot & assign technician/radiologist |
| `POST` | `/api/v1/Radiology/orders/{orderId}/acquire-image` | `Radiology.Order.Schedule` | Mark study `ImageAcquired` via `IPacsDicomAdapter` (generates `2.25.*` DICOM UID & PACS viewer ref) |
| `PUT` | `/api/v1/Radiology/orders/{orderId}/report` | `Radiology.Report.Create` | Create/update structured radiology report Draft (`409` if already Approved) |
| `POST` | `/api/v1/Radiology/orders/{orderId}/report/verify` | `Radiology.Report.Verify` | Verify radiology diagnostic report (`Draft` -> `Verified`) |
| `POST` | `/api/v1/Radiology/orders/{orderId}/report/approve` | `Radiology.Report.Approve` | Approve & lock final radiology report (`409` if unverified) |

---

## 8. Phase 7 Endpoints — Pharmacy & Inventory (`18` Swagger Paths)

### Pharmacy Operations (`/api/v1/Pharmacy`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/Pharmacy/medicines` | `Pharmacy.Medicine.View` | List/search medicine catalog with non-expired stock & low-stock flags |
| `POST` | `/api/v1/Pharmacy/medicines` | `Pharmacy.Medicine.Create` | Register medicine master record with reorder threshold & Rx classification |
| `GET` | `/api/v1/Pharmacy/batches` | `Pharmacy.Medicine.View` | List branch medicine batches sorted by expiry (optionally filter out expired) |
| `POST` | `/api/v1/Pharmacy/batches` | `Pharmacy.Stock.Manage` | Receive stock batch (`400` if already expired), post `BatchReceipt` ledger |
| `GET` | `/api/v1/Pharmacy/sales` | `Pharmacy.Medicine.View` | Scoped paginated prescription dispense & OTC sale records |
| `GET` | `/api/v1/Pharmacy/sales/{id}` | `Pharmacy.Medicine.View` | Retrieve sale/dispense details & batch lot breakdown |
| `POST` | `/api/v1/Pharmacy/prescriptions/{prescriptionId}/dispense` | `Pharmacy.Prescription.Dispense` | Dispense approved Rx via FEFO (default) / FIFO excluding expired batches |
| `POST` | `/api/v1/Pharmacy/otc-sales` | `Pharmacy.Sale.Create` | Complete OTC sale (`409` if Rx-required medicine) with FEFO/FIFO batch deduction |
| `POST` | `/api/v1/Pharmacy/sales/{saleId}/returns` | `Pharmacy.Return.Process` | Process audited patient return with optional batch restocking & ledger entry |
| `GET` | `/api/v1/Pharmacy/alerts` | `Pharmacy.Medicine.View` | Retrieve low-stock medicines, expiring-soon batches, and expired stock lots |

### Inventory, Procurement & Requisitions (`/api/v1/Inventory`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/Inventory/suppliers` | `Inventory.Item.View` | List approved hospital suppliers |
| `POST` | `/api/v1/Inventory/suppliers` | `Inventory.Supplier.Manage` | Register supplier profile with payment terms & tax metadata |
| `GET` | `/api/v1/Inventory/items` | `Inventory.Item.View` | List inventory items with live branch stock balance & low-stock flag |
| `POST` | `/api/v1/Inventory/items` | `Inventory.Item.Create` | Create general hospital inventory/consumable item definition |
| `GET` | `/api/v1/Inventory/requisitions` | `Inventory.Item.View` | List department stock requisitions |
| `POST` | `/api/v1/Inventory/requisitions` | `Inventory.Item.Create` | Submit department stock requisition (`Submitted`) |
| `POST` | `/api/v1/Inventory/requisitions/{id}/decide` | `Inventory.Requisition.Approve` | Approve or reject pending stock requisition |
| `POST` | `/api/v1/Inventory/requisitions/{id}/issue` | `Inventory.Stock.Adjust` | Issue approved requisition from branch stock (`409` if insufficient stock) |
| `GET` | `/api/v1/Inventory/purchase-orders` | `Inventory.Item.View` | List procurement purchase orders & line receipts |
| `POST` | `/api/v1/Inventory/purchase-orders` | `Inventory.Item.Create` | Draft supplier purchase order |
| `POST` | `/api/v1/Inventory/purchase-orders/{id}/approve` | `Inventory.PurchaseOrder.Approve` | Approve Draft purchase order (`Approved`) |
| `POST` | `/api/v1/Inventory/purchase-orders/{id}/receive-goods` | `Inventory.Item.Edit` | Post Goods Receipt Note (`GRN-`) updating branch stock & PO status (`409` on Draft PO) |
| `POST` | `/api/v1/Inventory/stock/adjust` | `Inventory.Stock.Adjust` | Audited positive/negative branch stock adjustment |
| `GET` | `/api/v1/Inventory/ledger` | `Inventory.Item.View` | View immutable `StockMovementLedger` audit history |

---

## 9. Phase 8 Endpoints — Billing, Insurance & Accounts (`27` Swagger Paths)

### Hospital Billing, Deposits & Payments (`/api/v1/Billing`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/Billing/taxes` | `Billing.Invoice.View` | List configured hospital tax rules (GST/VAT/Service Tax) |
| `POST` | `/api/v1/Billing/taxes` | `Billing.Tax.Manage` | Create hospital tax configuration |
| `GET` | `/api/v1/Billing/packages` | `Billing.Invoice.View` | List bundled clinical tariff packages |
| `POST` | `/api/v1/Billing/packages` | `Billing.Tax.Manage` | Create multi-item billing package |
| `GET` | `/api/v1/Billing/invoices` | `Billing.Invoice.View` | Scoped, paginated invoices filtered by category, patient & status |
| `GET` | `/api/v1/Billing/invoices/{id}` | `Billing.Invoice.View` | Retrieve full invoice with line items, taxes, discounts & receipts |
| `POST` | `/api/v1/Billing/invoices` | `Billing.Invoice.Create` | Create Draft invoice (line items or expanded package) |
| `POST` | `/api/v1/Billing/invoices/from-encounter` | `Billing.Invoice.Create` | Auto-generate invoice from OPD, IPD Admission, Lab, Radiology, or Pharmacy charges |
| `POST` | `/api/v1/Billing/invoices/{id}/discount` | `Billing.Discount.Approve` | Approve & recalculate taxes after discount on Draft invoice |
| `POST` | `/api/v1/Billing/invoices/{id}/approve` | `Billing.Invoice.Approve` | Approve Draft invoice & post DR `1100 Patient AR` / CR `4000 Revenue` + CR `2200 Tax` |
| `POST` | `/api/v1/Billing/invoices/{id}/cancel` | `Billing.Invoice.Cancel` | Cancel unpaid invoice with reversing GL journal entry |
| `GET` | `/api/v1/Billing/deposits` | `Billing.Invoice.View` | List patient advance security deposits |
| `POST` | `/api/v1/Billing/deposits` | `Billing.Payment.Create` | Receive patient advance deposit & post DR Cash/Bank / CR `2100 Advances` |
| `POST` | `/api/v1/Billing/invoices/{id}/payments` | `Billing.Payment.Create` | Record multi-tender receipt (Cash/Card/UPI/Bank/Cheque/Deposit) blocking overpayment (`409`) |
| `POST` | `/api/v1/Billing/invoices/{id}/refunds` | `Billing.Refund.Approve` | Issue authorized refund voucher (`409` if exceeding net paid) + GL journal |

### Insurance & TPA Claims (`/api/v1/Insurance`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/Insurance/providers` | `Insurance.Claim.View` | List empaneled insurers & TPAs |
| `POST` | `/api/v1/Insurance/providers` | `Insurance.Provider.Manage` | Register insurance carrier or TPA |
| `GET` | `/api/v1/Insurance/policies` | `Insurance.Claim.View` | List patient insurance policies |
| `POST` | `/api/v1/Insurance/policies` | `Insurance.Provider.Manage` | Enroll patient policy with coverage limits & copay % |
| `POST` | `/api/v1/Insurance/policies/{policyId}/verify` | `Insurance.Provider.Manage` | Verify active non-expired patient policy |
| `GET` | `/api/v1/Insurance/claims` | `Insurance.Claim.View` | Scoped, paginated pre-auth and claim queue |
| `GET` | `/api/v1/Insurance/claims/{id}` | `Insurance.Claim.View` | Retrieve claim details & adjudication timeline |
| `POST` | `/api/v1/Insurance/claims` | `Insurance.Claim.Create` | Initiate pre-auth or claim (`409` if policy unverified, expired, or over limit) |
| `POST` | `/api/v1/Insurance/claims/{id}/pre-auth/approve` | `Insurance.Claim.Approve` | Approve pre-authorization with `PreAuthCode` |
| `POST` | `/api/v1/Insurance/claims/{id}/submit` | `Insurance.Claim.Create` | Submit pre-authorized/queried claim to payer |
| `POST` | `/api/v1/Insurance/claims/{id}/query` | `Insurance.Claim.Reject` | Record payer clarification query |
| `POST` | `/api/v1/Insurance/claims/{id}/approve` | `Insurance.Claim.Approve` | Approve claim adjudication amount |
| `POST` | `/api/v1/Insurance/claims/{id}/reject` | `Insurance.Claim.Reject` | Record claim/pre-auth denial reason |
| `POST` | `/api/v1/Insurance/claims/{id}/settle` | `Insurance.Claim.Approve` | Settle approved claim (`409` if unapproved), credit linked invoice & post GL |

### Accounts & General Ledger (`/api/v1/Accounts`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `POST` | `/api/v1/Accounts/initialize/{hospitalId}` | `Accounts.Account.Manage` | Idempotently initialize standard hospital Chart of Accounts (`1000`..`5000`) |
| `GET` | `/api/v1/Accounts/chart` | `Accounts.Account.View` | View hospital Chart of Accounts with live net balances |
| `POST` | `/api/v1/Accounts/chart` | `Accounts.Account.Manage` | Add custom GL account |
| `GET` | `/api/v1/Accounts/journals` | `Accounts.Journal.View` | View immutable posted double-entry journals |
| `POST` | `/api/v1/Accounts/journals` | `Accounts.Journal.Post` | Post balanced double-entry manual journal (`400`/`409` if `DR != CR`) |
| `GET` | `/api/v1/Accounts/reports/trial-balance` | `Reports.Financial.View` | Live database Trial Balance verifying `GrandTotalDebit == GrandTotalCredit` |
| `GET` | `/api/v1/Accounts/reports/financial-statements` | `Reports.Financial.View` | Live P&L (`Revenue - Expense = Net Income`), Balance Sheet & Receivables summary |

---

## 10. Phase 9 Endpoints — Operational Modules, Telemedicine & Patient Portal (`28` Swagger Paths)

### Operation Theatre (`/api/v1/OperationTheatre`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/OperationTheatre/theatres` | `OT.Schedule.View` | List branch OT suites and occupancy status |
| `POST` | `/api/v1/OperationTheatre/theatres` | `OT.Schedule.Manage` | Register operating theatre suite |
| `GET` | `/api/v1/OperationTheatre/surgeries` | `OT.Schedule.View` | List surgical schedules, pre-op status & operative records |
| `POST` | `/api/v1/OperationTheatre/surgeries` | `OT.Schedule.Manage` | Schedule surgery (`409` on overlapping theatre slot) |
| `POST` | `/api/v1/OperationTheatre/surgeries/{id}/pre-op` | `OT.Record.Manage` | Record safety checklist, surgical consent & anesthesia plan |
| `POST` | `/api/v1/OperationTheatre/surgeries/{id}/start` | `OT.Record.Manage` | Start surgery (`409` if checklist or consent incomplete) |
| `POST` | `/api/v1/OperationTheatre/surgeries/{id}/complete` | `OT.Record.Manage` | Complete surgery with operative findings & release OT room |

### Blood Bank (`/api/v1/BloodBank`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/BloodBank/donors` | `BloodBank.Inventory.View` | List registered voluntary donors |
| `POST` | `/api/v1/BloodBank/donors` | `BloodBank.Donor.Manage` | Register blood donor (`DNR-` sequence) |
| `GET` | `/api/v1/BloodBank/bags` | `BloodBank.Inventory.View` | List blood bag stock ordered by expiry date |
| `POST` | `/api/v1/BloodBank/bags` | `BloodBank.Donor.Manage` | Collect donation into `Quarantined` bag state |
| `POST` | `/api/v1/BloodBank/bags/{id}/screen` | `BloodBank.Donor.Manage` | Record infectious screening (`SafeCleared` -> `Available` or `Reactive` -> `Discarded`) |
| `GET` | `/api/v1/BloodBank/transfusions` | `BloodBank.Inventory.View` | List issued blood bag transfusion records |
| `POST` | `/api/v1/BloodBank/transfusions/issue` | `BloodBank.Bag.Issue` | Verify `Compatible` cross-match and issue `SafeCleared` non-expired bag (`409` otherwise) |

### HR & Payroll (`/api/v1/HrPayroll`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` | `/api/v1/HrPayroll/leaves` | `HR.Employee.View` | List staff leave requests |
| `POST` | `/api/v1/HrPayroll/leaves` | `HR.Employee.View` | Submit leave request |
| `POST` | `/api/v1/HrPayroll/leaves/{id}/decide` | `HR.Leave.Approve` | Approve or reject leave request |
| `GET` | `/api/v1/HrPayroll/salary-structures` | `HR.Payroll.Manage` | List active staff compensation structures |
| `PUT` | `/api/v1/HrPayroll/salary-structures` | `HR.Payroll.Manage` | Create/update staff compensation & deductions |
| `GET` | `/api/v1/HrPayroll/payroll-runs` | `HR.Payroll.Manage` | List processed monthly payroll batches & payslips |
| `POST` | `/api/v1/HrPayroll/payroll-runs` | `HR.Payroll.Manage` | Execute monthly payroll automatically deducting approved unpaid leave days |

### Ambulance, Maintenance & Biomedical Waste (`/api/v1/FacilityOperations`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` / `POST` | `/api/v1/FacilityOperations/ambulances` | `Ambulance.Vehicle.View` / `Ambulance.Trip.Dispatch` | Manage ambulance fleet & status |
| `GET` / `POST` | `/api/v1/FacilityOperations/ambulance-trips`, `/dispatch`, `/{id}/complete` | `Ambulance.Vehicle.View` / `Ambulance.Trip.Dispatch` | Dispatch available vehicle (`409` if `OnTrip`) & record trip odometer delta |
| `GET` / `POST` | `/api/v1/FacilityOperations/equipment`, `/tickets`, `/{id}/resolve` | `Facility.Maintenance.View` / `Manage` | Track biomedical equipment & repair ticket lifecycle |
| `GET` / `POST` | `/api/v1/FacilityOperations/waste-logs` | `Facility.Maintenance.View` / `Waste.Record` | Log biomedical waste manifests (`BMW-`) |

### Telemedicine & Strictly Self-Scoped Patient Portal (`/api/v1/Telemedicine` & `/api/v1/PatientPortal`)
| Method | Route | Permission Required | Description |
|---|---|---|---|
| `GET` / `POST` | `/api/v1/Telemedicine/sessions`, `/{id}/start`, `/{id}/complete` | `Telemedicine.Session.View` / `Manage` | Schedule WebRTC bridge calls (`DefaultTelemedicineProviderAdapter`); enforces patient consent (`409` if unconsented) |
| `GET` | `/api/v1/PatientPortal/summary` | `Telemedicine.Portal.Access` | Returns ONLY the authenticated patient's (`Patient.UserId == UserGuidId`) own appointments, Rx, approved labs/imaging, invoices, telemed & feedback (`403` if unlinked) |
| `POST` | `/api/v1/PatientPortal/feedback` | `Telemedicine.Portal.Access` | Submit feedback strictly tied to authenticated patient identity |
| `POST` | `/api/v1/PatientPortal/telemedicine/{sessionId}/consent` | `Telemedicine.Portal.Access` | Record patient telemedicine consent strictly on own session (`403` for other patients) |
