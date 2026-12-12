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
public sealed class Phase5ClinicalAndIpdTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase5ClinicalAndIpdTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Phase5_EmrVersioning_AllergyPrescriptionSafety_BedConcurrency_MultiClearanceDischarge_And_EmergencyToIpd_ShouldWork()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        // Setup Hospitals, Branches, Departments
        var h1 = await CreateHospitalAsync(superClient, "Phase5 Multispecialty Hospital", "P5HOSP1");
        var h2 = await CreateHospitalAsync(superClient, "Phase5 Remote Hospital", "P5HOSP2");

        var b1 = await CreateBranchAsync(superClient, h1.Id, "Main Inpatient Tower", "P5B1A");
        var b2 = await CreateBranchAsync(superClient, h2.Id, "Remote Tower", "P5B2A");

        var deptMed = await CreateDepartmentAsync(superClient, h1.Id, b1.Id, "Internal Medicine", "P5MED");
        var deptEmerg = await CreateDepartmentAsync(superClient, h1.Id, b1.Id, "Emergency", "P5EMR");
        _ = await CreateDepartmentAsync(superClient, h2.Id, b2.Id, "Medicine", "P5RMED");

        // Resolve Roles
        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var recepRoleId = await GetRoleIdAsync("Receptionist");
        var patRegRoleId = await GetRoleIdAsync("Patient Registration Officer");
        var doctorRoleId = await GetRoleIdAsync("Doctor");
        var nurseRoleId = await GetRoleIdAsync("Nurse");
        var headNurseRoleId = await GetRoleIdAsync("Head Nurse");
        var pharmRoleId = await GetRoleIdAsync("Pharmacist");
        var billingRoleId = await GetRoleIdAsync("Billing Executive");
        var emergRoleId = await GetRoleIdAsync("Emergency Department Staff");

        // Create Users
        _ = await CreateUserAsync(superClient, "p5_admin_h1", "p5.admin1@hms.local", "P5 H1 Admin",
            UserPortalType.HospitalAdmin, [hospAdminRoleId], h1.Id, null, null);
        _ = await CreateUserAsync(superClient, "p5_admin_h2", "p5.admin2@hms.local", "P5 H2 Admin",
            UserPortalType.HospitalAdmin, [hospAdminRoleId], h2.Id, null, null);
        _ = await CreateUserAsync(superClient, "p5_recep_h1", "p5.recep1@hms.local", "P5 Receptionist",
            UserPortalType.Staff, [recepRoleId, patRegRoleId], h1.Id, b1.Id, null);
        _ = await CreateUserAsync(superClient, "p5_doctor_h1", "p5.doctor1@hms.local", "Dr. Arjun Verma",
            UserPortalType.Staff, [doctorRoleId], h1.Id, b1.Id, null);
        var nurseUser = await CreateUserAsync(superClient, "p5_nurse_h1", "p5.nurse1@hms.local", "Nurse Meera Nair",
            UserPortalType.Staff, [nurseRoleId], h1.Id, b1.Id, null);
        _ = await CreateUserAsync(superClient, "p5_headnurse_h1", "p5.headnurse1@hms.local", "Head Nurse Sunita Rao",
            UserPortalType.Staff, [headNurseRoleId], h1.Id, b1.Id, null);
        _ = await CreateUserAsync(superClient, "p5_pharm_h1", "p5.pharm1@hms.local", "Pharm Ritu Jain",
            UserPortalType.Staff, [pharmRoleId], h1.Id, b1.Id, null);
        _ = await CreateUserAsync(superClient, "p5_billing_h1", "p5.billing1@hms.local", "BillExec Suresh Rao",
            UserPortalType.Staff, [billingRoleId], h1.Id, b1.Id, null);
        _ = await CreateUserAsync(superClient, "p5_emerg_h1", "p5.emerg1@hms.local", "ED Nurse Tanya Roy",
            UserPortalType.Staff, [emergRoleId, patRegRoleId], h1.Id, b1.Id, null);

        var admin1Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p5_admin_h1", "StrongPass@2026!");
        var admin2Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p5_admin_h2", "StrongPass@2026!");
        var recepClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p5_recep_h1", "StrongPass@2026!");
        var docClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p5_doctor_h1", "StrongPass@2026!");
        var nurseClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p5_nurse_h1", "StrongPass@2026!");
        var headNurseClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p5_headnurse_h1", "StrongPass@2026!");
        var pharmClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p5_pharm_h1", "StrongPass@2026!");
        var billingClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p5_billing_h1", "StrongPass@2026!");
        var emergClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p5_emerg_h1", "StrongPass@2026!");

        // Create Doctor & 3 Patients
        var doc1 = await CreateDoctorAsync(admin1Client, h1.Id, b1.Id, deptMed.Id, "P5-MCI-001", "Dr. Arjun Verma", "arjun@p5.hms.local");
        var p1 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Vikramaditya Sen", "9811100001");
        var p2 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Ananya Deshmukh", "9811100002");
        var p3 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Kabir Chauhan", "9811100003");

        // 1. ALLERGY TRACKING & PRESCRIPTION SAFETY CHECK
        var allergyResp = await docClient.PostAsJsonAsync("/api/v1/clinical-emr/allergies", new CreatePatientAllergyRequest
        {
            HospitalId = h1.Id,
            PatientId = p1.Id,
            Allergen = "Amoxicillin",
            AllergyType = "Drug",
            Severity = AllergySeverity.Severe,
            Reaction = "Urticaria and bronchospasm"
        });
        allergyResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Receptionist must NOT have access to Clinical EMR or Prescriptions
        (await recepClient.GetAsync("/api/v1/clinical-emr/records")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await superClient.GetAsync("/api/v1/clinical-emr/records")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // SuperAdmin CAN view ward inventory metadata
        (await superClient.GetAsync($"/api/v1/wards-beds/wards?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Prescribing conflicting allergen WITHOUT acknowledgment -> 409 Conflict
        var unackedRxResp = await docClient.PostAsJsonAsync("/api/v1/prescriptions", new CreatePrescriptionRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            PatientId = p1.Id,
            DoctorId = doc1.Id,
            AcknowledgeAllergyWarnings = false,
            Items =
            [
                new PrescriptionItemInput
                {
                    MedicineName = "Amoxicillin 500mg",
                    DosageForm = "Capsule",
                    Dosage = "500 mg",
                    Route = "Oral",
                    Frequency = "TID",
                    DurationDays = 5,
                    Quantity = 15
                }
            ]
        });
        unackedRxResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Prescribing WITH explicit clinician acknowledgment -> 201 Created + Approved
        var ackedRxResp = await docClient.PostAsJsonAsync("/api/v1/prescriptions", new CreatePrescriptionRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            PatientId = p1.Id,
            DoctorId = doc1.Id,
            AcknowledgeAllergyWarnings = true,
            Notes = "Challenge dose under observation",
            Items =
            [
                new PrescriptionItemInput
                {
                    MedicineName = "Amoxicillin 500mg",
                    DosageForm = "Capsule",
                    Dosage = "500 mg",
                    Route = "Oral",
                    Frequency = "TID",
                    DurationDays = 5,
                    Quantity = 15
                }
            ]
        });
        ackedRxResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var rxDto = (await ackedRxResp.Content.ReadFromJsonAsync<ApiResponse<PrescriptionDto>>())!.Data!;
        rxDto.WarningSummary.Should().Contain("Amoxicillin");

        var approveRxResp = await docClient.PostAsJsonAsync($"/api/v1/prescriptions/{rxDto.Id}/approve", new ApprovePrescriptionRequest
        {
            AcknowledgeAllergyWarnings = true
        });
        approveRxResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await approveRxResp.Content.ReadFromJsonAsync<ApiResponse<PrescriptionDto>>())!.Data!.Status.Should().Be(PrescriptionStatus.Approved);

        // 2. VERSIONED EMR: DRAFT -> SIGN LOCK -> AUDITED AMENDMENT (NEVER OVERWRITES SIGNED VERSIONS)
        var draftResp = await docClient.PostAsJsonAsync("/api/v1/clinical-emr/records", new CreateClinicalRecordRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            PatientId = p1.Id,
            DoctorId = doc1.Id,
            RecordType = "HistoryAndPhysical",
            Title = "Initial Cardiology Assessment",
            PresentComplaints = "Chest tightness on exertion",
            Diagnosis = "Suspected stable angina",
            TreatmentPlan = "Troponin series, ECG, Aspirin"
        });
        draftResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var emr = (await draftResp.Content.ReadFromJsonAsync<ApiResponse<ClinicalRecordDto>>())!.Data!;
        emr.Status.Should().Be(ClinicalRecordStatus.Draft);

        var editDraftResp = await docClient.PutAsJsonAsync($"/api/v1/clinical-emr/records/{emr.Id}", new UpdateClinicalRecordRequest
        {
            Title = "Initial Cardiology Assessment (Refined)",
            PresentComplaints = "Chest tightness on exertion for 3 days",
            Diagnosis = "Suspected unstable angina",
            TreatmentPlan = "Troponin I, ECG, Clopidogrel + Aspirin"
        });
        editDraftResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var signResp = await docClient.PostAsync($"/api/v1/clinical-emr/records/{emr.Id}/sign", null);
        signResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var signedEmr = (await signResp.Content.ReadFromJsonAsync<ApiResponse<ClinicalRecordDto>>())!.Data!;
        signedEmr.Status.Should().Be(ClinicalRecordStatus.Signed);
        signedEmr.SignedBy.Should().NotBeNullOrWhiteSpace();

        // Direct PUT overwrite of signed record MUST be rejected (409 Conflict)
        var lockedEditResp = await docClient.PutAsJsonAsync($"/api/v1/clinical-emr/records/{emr.Id}", new UpdateClinicalRecordRequest
        {
            Title = "Tampered Note",
            Diagnosis = "Changed diagnosis silently"
        });
        lockedEditResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Audited Amendment creates v2 while preserving immutable v1 snapshot
        var amendResp = await docClient.PostAsJsonAsync($"/api/v1/clinical-emr/records/{emr.Id}/amend", new AmendClinicalRecordRequest
        {
            AmendmentReason = "Updated after high-sensitivity Troponin lab result returned positive",
            Title = "Cardiology Assessment (Amended Post-Troponin)",
            PresentComplaints = "Chest tightness on exertion for 3 days",
            Diagnosis = "NSTEMI",
            TreatmentPlan = "Admit to ICU, Heparin infusion, Coronary angiography"
        });
        amendResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var amendedEmr = (await amendResp.Content.ReadFromJsonAsync<ApiResponse<ClinicalRecordDto>>())!.Data!;
        amendedEmr.Status.Should().Be(ClinicalRecordStatus.Amended);
        amendedEmr.CurrentVersionNumber.Should().Be(4);
        amendedEmr.Versions.Should().HaveCount(4);
        amendedEmr.Versions.First(v => v.VersionNumber == 1).Diagnosis.Should().Be("Suspected stable angina");
        amendedEmr.Versions.First(v => v.VersionNumber == 3).Diagnosis.Should().Be("Suspected unstable angina");
        amendedEmr.Versions.First(v => v.VersionNumber == 4).Diagnosis.Should().Be("NSTEMI");

        // 3. WARDS, ROOMS, BEDS & CONCURRENT BED ALLOCATION GUARD
        var wardResp = await admin1Client.PostAsJsonAsync("/api/v1/wards-beds/wards", new CreateWardRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            Name = "Medical Ward A",
            Code = "P5WA",
            WardCategory = "General Ward",
            Floor = "3rd Floor",
            TotalCapacity = 10
        });
        wardResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var ward = (await wardResp.Content.ReadFromJsonAsync<ApiResponse<WardDto>>())!.Data!;

        var roomResp = await admin1Client.PostAsJsonAsync("/api/v1/wards-beds/rooms", new CreateRoomRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            WardId = ward.Id,
            RoomNumber = "R301",
            RoomType = "Semi-Private",
            DailyCharge = 2500m
        });
        roomResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var room = (await roomResp.Content.ReadFromJsonAsync<ApiResponse<RoomDto>>())!.Data!;

        var b01 = await CreateBedAsync(admin1Client, h1.Id, b1.Id, ward.Id, room.Id, "B-01");
        var b02 = await CreateBedAsync(admin1Client, h1.Id, b1.Id, ward.Id, room.Id, "B-02");
        var b03 = await CreateBedAsync(admin1Client, h1.Id, b1.Id, ward.Id, room.Id, "B-03");

        // Admit Patient 1 directly into B-01
        var adm1Resp = await docClient.PostAsJsonAsync("/api/v1/admissions", new CreateAdmissionRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            DoctorId = doc1.Id,
            PatientId = p1.Id,
            AdmissionType = AdmissionType.Planned,
            InitialBedId = b01.Id,
            AutoApproveIfAuthorized = true,
            AdmittingDiagnosis = "NSTEMI requiring telemetry monitoring"
        });
        adm1Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var adm1 = (await adm1Resp.Content.ReadFromJsonAsync<ApiResponse<AdmissionDto>>())!.Data!;
        adm1.Status.Should().Be(AdmissionStatus.Active);
        adm1.CurrentBedId.Should().Be(b01.Id);

        // Admit Patient 2 and Patient 3 without beds, approve both, then race concurrently for Bed B-02
        var adm2 = await CreateUnassignedApprovedAdmissionAsync(docClient, admin1Client, h1.Id, b1.Id, deptMed.Id, doc1.Id, p2.Id);
        var adm3 = await CreateUnassignedApprovedAdmissionAsync(docClient, admin1Client, h1.Id, b1.Id, deptMed.Id, doc1.Id, p3.Id);

        // Ordinary Nurse does NOT hold Beds.Bed.Allocate or Nursing.Assignment.Manage (403 Forbidden)
        (await nurseClient.PostAsJsonAsync($"/api/v1/admissions/{adm2.Id}/bed-allocation",
            new AllocateOrTransferBedRequest { TargetBedId = b02.Id, TransferReason = "Unauthorized bed alloc" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var raceTask1 = headNurseClient.PostAsJsonAsync($"/api/v1/admissions/{adm2.Id}/bed-allocation",
            new AllocateOrTransferBedRequest { TargetBedId = b02.Id, TransferReason = "Race Allocation A" });
        var raceTask2 = admin1Client.PostAsJsonAsync($"/api/v1/admissions/{adm3.Id}/bed-allocation",
            new AllocateOrTransferBedRequest { TargetBedId = b02.Id, TransferReason = "Race Allocation B" });
        var raceResults = await Task.WhenAll(raceTask1, raceTask2);
        raceResults.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        raceResults.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(1);

        // Transfer Admission 1 from B-01 -> B-03; B-01 must transition to Cleaning
        var transferResp = await headNurseClient.PostAsJsonAsync($"/api/v1/admissions/{adm1.Id}/bed-allocation",
            new AllocateOrTransferBedRequest { TargetBedId = b03.Id, TransferReason = "Moved to step-down telemetry bed" });
        transferResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var adm1AfterTransfer = (await transferResp.Content.ReadFromJsonAsync<ApiResponse<AdmissionDto>>())!.Data!;
        adm1AfterTransfer.CurrentBedId.Should().Be(b03.Id);

        var bedsAfterTransfer = (await (await admin1Client.GetAsync($"/api/v1/wards-beds/beds?wardId={ward.Id}"))
            .Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<BedDto>>>())!.Data!;
        bedsAfterTransfer.First(b => b.Id == b01.Id).Status.Should().Be(BedStatus.Cleaning);
        bedsAfterTransfer.First(b => b.Id == b03.Id).Status.Should().Be(BedStatus.Occupied);

        // 4. NURSING CARE: ASSIGNMENTS, VITALS, CARE NOTES & MAR EXECUTION
        var nurseAssignResp = await headNurseClient.PostAsJsonAsync($"/api/v1/nursing/admissions/{adm1.Id}/assignments", new AssignNurseRequest
        {
            NurseUserId = nurseUser.Id,
            NurseName = nurseUser.FullName,
            ShiftName = "Day",
            HandoverNotes = "Monitor troponin & pain score q4h"
        });
        nurseAssignResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var vitalsResp = await nurseClient.PostAsJsonAsync($"/api/v1/nursing/admissions/{adm1.Id}/vitals", new RecordNursingVitalsRequest
        {
            TemperatureCelsius = 37.0m,
            SystolicBp = 122,
            DiastolicBp = 78,
            PulseRate = 76,
            RespiratoryRate = 16,
            SpO2Percent = 98m,
            IntakeMl = 1200,
            OutputMl = 950,
            PainScore = 1,
            FallRiskLevel = "Low"
        });
        vitalsResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var nurseNoteResp = await nurseClient.PostAsJsonAsync($"/api/v1/nursing/admissions/{adm1.Id}/notes", new CreateNursingNoteRequest
        {
            NoteCategory = "TelemetryObservation",
            Notes = "Normal sinus rhythm, IV site clean."
        });
        nurseNoteResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var marSchedResp = await nurseClient.PostAsJsonAsync($"/api/v1/nursing/admissions/{adm1.Id}/mar", new ScheduleMarRequest
        {
            MedicationName = "Aspirin 75mg",
            Dosage = "75 mg",
            Route = "Oral"
        });
        marSchedResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var mar = (await marSchedResp.Content.ReadFromJsonAsync<ApiResponse<MarRecordDto>>())!.Data!;

        var marExecResp = await nurseClient.PostAsJsonAsync($"/api/v1/nursing/mar/{mar.Id}/execute", new ExecuteMarRequest
        {
            Status = MarStatus.Administered,
            Notes = "Taken with water"
        });
        marExecResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await marExecResp.Content.ReadFromJsonAsync<ApiResponse<MarRecordDto>>())!.Data!.Status.Should().Be(MarStatus.Administered);

        // 5. MULTI-CLEARANCE DISCHARGE & BED RELEASE
        var planResp = await docClient.PostAsJsonAsync($"/api/v1/admissions/{adm1.Id}/discharge/plan", new PlanDischargeRequest
        {
            FinalDiagnosis = "NSTEMI, medically stabilized",
            TreatmentGiven = "Antiplatelets, beta-blocker, telemetry"
        });
        planResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Role separation check: Nurse CANNOT grant Billing clearance (403 Forbidden)
        (await nurseClient.PostAsync($"/api/v1/admissions/{adm1.Id}/discharge/clearances/billing", null))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await docClient.PostAsync($"/api/v1/admissions/{adm1.Id}/discharge/clearances/doctor", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await nurseClient.PostAsync($"/api/v1/admissions/{adm1.Id}/discharge/clearances/nursing", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await pharmClient.PostAsync($"/api/v1/admissions/{adm1.Id}/discharge/clearances/pharmacy", null)).StatusCode.Should().Be(HttpStatusCode.OK);

        // Finalize BEFORE Billing clearance MUST fail (409 Conflict)
        var prematureFinalize = await docClient.PostAsJsonAsync($"/api/v1/admissions/{adm1.Id}/discharge/finalize", new FinalizeDischargeRequest
        {
            FinalDiagnosis = "NSTEMI, medically stabilized"
        });
        prematureFinalize.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Grant Billing clearance -> Finalize succeeds -> Admission Discharged & Bed B-03 -> Cleaning
        (await billingClient.PostAsync($"/api/v1/admissions/{adm1.Id}/discharge/clearances/billing", null)).StatusCode.Should().Be(HttpStatusCode.OK);

        var finalResp = await docClient.PostAsJsonAsync($"/api/v1/admissions/{adm1.Id}/discharge/finalize", new FinalizeDischargeRequest
        {
            FinalDiagnosis = "NSTEMI, medically stabilized",
            ConditionAtDischarge = "Hemodynamically stable",
            FollowUpInstructions = "Cardiology OPD in 1 week"
        });
        finalResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var finalDetail = (await finalResp.Content.ReadFromJsonAsync<ApiResponse<AdmissionDetailDto>>())!.Data!;
        finalDetail.Admission.Status.Should().Be(AdmissionStatus.Discharged);
        finalDetail.DischargeSummary!.IsFinalized.Should().BeTrue();

        var bedsAfterDischarge = (await (await admin1Client.GetAsync($"/api/v1/wards-beds/beds?wardId={ward.Id}"))
            .Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<BedDto>>>())!.Data!;
        bedsAfterDischarge.First(b => b.Id == b03.Id).Status.Should().Be(BedStatus.Cleaning);

        // 6. EMERGENCY TRIAGE & EMERGENCY-TO-IPD CONVERSION
        var emergRegResp = await emergClient.PostAsJsonAsync("/api/v1/emergency", new RegisterEmergencyCaseRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptEmerg.Id,
            PatientId = p1.Id,
            PatientName = p1.FullName,
            ArrivalMode = "Ambulance",
            TriageCategory = TriageLevel.EmergentOrange,
            ChiefComplaint = "Recurrent exertional chest pain",
            AssignedDoctorId = doc1.Id
        });
        emergRegResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var ec = (await emergRegResp.Content.ReadFromJsonAsync<ApiResponse<EmergencyCaseDto>>())!.Data!;

        var triageResp = await emergClient.PostAsJsonAsync($"/api/v1/emergency/{ec.Id}/triage", new RecordTriageRequest
        {
            TriageLevel = TriageLevel.ResuscitationRed,
            SystolicBp = 90,
            DiastolicBp = 58,
            PulseRate = 114,
            SpO2Percent = 91m,
            ConsciousnessLevel = "Alert",
            AllergiesFlagged = "Amoxicillin"
        });
        triageResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await triageResp.Content.ReadFromJsonAsync<ApiResponse<EmergencyCaseDto>>())!.Data!.TriageCategory.Should().Be(TriageLevel.ResuscitationRed);

        // Reset Bed B-01 from Cleaning -> Available then admit Emergency case into IPD using B-01
        (await admin1Client.PutAsJsonAsync($"/api/v1/wards-beds/beds/{b01.Id}/status", new UpdateBedStatusRequest { Status = BedStatus.Available }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var admitFromEdResp = await emergClient.PostAsJsonAsync($"/api/v1/emergency/{ec.Id}/admit-to-ipd", new AdmitEmergencyToIpdRequest
        {
            DepartmentId = deptMed.Id,
            DoctorId = doc1.Id,
            PatientId = p1.Id,
            InitialBedId = b01.Id,
            AdmittingDiagnosis = "Acute Coronary Syndrome via ED"
        });
        admitFromEdResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var edAdmission = (await admitFromEdResp.Content.ReadFromJsonAsync<ApiResponse<AdmissionDto>>())!.Data!;
        edAdmission.EmergencyCaseId.Should().Be(ec.Id);
        edAdmission.Status.Should().Be(AdmissionStatus.Active);

        // 7. CROSS-HOSPITAL ISOLATION & AUDIT TRAIL VERIFICATION
        (await admin2Client.GetAsync($"/api/v1/admissions/{edAdmission.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/emergency/{ec.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        (await db.AuditLogs.AnyAsync(a => a.Action == "EMR_RECORD_SIGN")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "EMR_RECORD_AMEND")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PRESCRIPTION_APPROVE")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "BED_ALLOCATE_OR_TRANSFER")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "DISCHARGE_FINALIZED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "EMERGENCY_ADMITTED_IPD")).Should().BeTrue();
    }

    private static async Task<BedDto> CreateBedAsync(HttpClient client, Guid hospitalId, Guid branchId, Guid wardId, Guid roomId, string bedNo)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/wards-beds/beds", new CreateBedRequest
        {
            HospitalId = hospitalId,
            BranchId = branchId,
            WardId = wardId,
            RoomId = roomId,
            BedNumber = bedNo,
            BedCategory = "General Bed",
            DailyRate = 1200m
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<BedDto>>())!.Data!;
    }

    private static async Task<AdmissionDto> CreateUnassignedApprovedAdmissionAsync(
        HttpClient docClient,
        HttpClient adminClient,
        Guid hospitalId,
        Guid branchId,
        Guid departmentId,
        Guid doctorId,
        Guid patientId)
    {
        var resp = await docClient.PostAsJsonAsync("/api/v1/admissions", new CreateAdmissionRequest
        {
            HospitalId = hospitalId,
            BranchId = branchId,
            DepartmentId = departmentId,
            DoctorId = doctorId,
            PatientId = patientId,
            AdmissionType = AdmissionType.Planned,
            AutoApproveIfAuthorized = false,
            AdmittingDiagnosis = "Observation admission"
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var adm = (await resp.Content.ReadFromJsonAsync<ApiResponse<AdmissionDto>>())!.Data!;

        var appResp = await adminClient.PostAsync($"/api/v1/admissions/{adm.Id}/approve", null);
        appResp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await appResp.Content.ReadFromJsonAsync<ApiResponse<AdmissionDto>>())!.Data!;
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
            name, code, $"REG-{code}", $"LIC-{code}", "Multi-Specialty Hospital",
            "500 Medical Center Rd", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000051", $"info@{code.ToLowerInvariant()}.hms.local"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient superClient, Guid hospitalId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            hospitalId, name, code, "500 Medical Center Rd", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000052", $"branch@{code.ToLowerInvariant()}.hms.local", true));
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
            hospitalId, branchId, null, null, fullName, "Male", new DateOnly(1979, 6, 15),
            "9833000051", email, regNo, "MBBS, MD", "Internal Medicine", 12, 800m, 30, null,
            [new DoctorDepartmentAssignmentInput(departmentId, branchId, true)]));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DoctorDto>>())!.Data!;
    }

    private static async Task<PatientDto> CreatePatientAsync(
        HttpClient client, Guid hospitalId, Guid branchId, string fullName, string contact)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/patients", new CreatePatientRequest(
            hospitalId, branchId, fullName, new DateOnly(1990, 5, 20), null, "Male", "O+",
            contact, $"{fullName.Replace(" ", ".").ToLowerInvariant()}@p5example.com", "General", "Walk-In",
            null, true, "14 Worli Sea Face", null, "Mumbai", "Maharashtra", "400018", "India",
            "Emergency Kin", "Spouse", "9899000051"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!.Patient;
    }

    private static async Task<UserDetailDto> CreateUserAsync(
        HttpClient superClient, string userName, string email, string fullName,
        UserPortalType portalType, List<Guid> roleIds, Guid hospitalId, Guid? branchId, Guid? departmentId)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            userName, email, fullName, "StrongPass@2026!", portalType,
            MustChangePassword: false,
            RoleIds: roleIds,
            Hospitals: [new HospitalScopeInput(hospitalId, null, null, true)],
            Branches: branchId.HasValue ? [new BranchScopeInput(hospitalId, branchId.Value, null, null, true)] : null,
            Departments: departmentId.HasValue ? [new DepartmentScopeInput(hospitalId, branchId, departmentId.Value, null, null, true)] : null));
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
