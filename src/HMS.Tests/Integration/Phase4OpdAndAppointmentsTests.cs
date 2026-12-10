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
public sealed class Phase4OpdAndAppointmentsTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase4OpdAndAppointmentsTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Phase4_Availability_BookingConflicts_Concurrency_OPD_Queue_And_Consultations_ShouldWork()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        // Create Hospitals H1 & H2 + Branches + Departments
        var h1 = await CreateHospitalAsync(superClient, "Phase4 Care Hospital", "P4HOSP1");
        var h2 = await CreateHospitalAsync(superClient, "Phase4 Other Hospital", "P4HOSP2");

        var b1 = await CreateBranchAsync(superClient, h1.Id, "Main OPD Wing", "P4B1A");
        var b1Other = await CreateBranchAsync(superClient, h1.Id, "Annex Clinic", "P4B1B");
        var b2 = await CreateBranchAsync(superClient, h2.Id, "Other City Wing", "P4B2A");

        var deptCard = await CreateDepartmentAsync(superClient, h1.Id, b1.Id, "Cardiology", "P4CARD");
        var deptOrtho = await CreateDepartmentAsync(superClient, h1.Id, b1.Id, "Orthopedics", "P4ORTH");
        var deptH2 = await CreateDepartmentAsync(superClient, h2.Id, b2.Id, "General Medicine", "P4GEN2");

        // Role IDs
        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var recepRoleId = await GetRoleIdAsync("Receptionist");
        var patRegRoleId = await GetRoleIdAsync("Patient Registration Officer");
        var doctorRoleId = await GetRoleIdAsync("Doctor");

        // Users
        var admin1User = await CreateUserAsync(superClient, "p4_admin_h1", "p4.admin1@hms.local", "P4 H1 Admin",
            UserPortalType.HospitalAdmin, [hospAdminRoleId], h1.Id, null, null);
        var admin2User = await CreateUserAsync(superClient, "p4_admin_h2", "p4.admin2@hms.local", "P4 H2 Admin",
            UserPortalType.HospitalAdmin, [hospAdminRoleId], h2.Id, null, null);
        var recepUser = await CreateUserAsync(superClient, "p4_recep_h1", "p4.recep1@hms.local", "P4 Receptionist",
            UserPortalType.Staff, [recepRoleId, patRegRoleId], h1.Id, b1.Id, null);
        var docCardUser = await CreateUserAsync(superClient, "p4_doc_card", "p4.doccard@hms.local", "Dr. Vikram Joshi",
            UserPortalType.Staff, [doctorRoleId], h1.Id, b1.Id, deptCard.Id);
        var docOrthoUser = await CreateUserAsync(superClient, "p4_doc_ortho", "p4.docortho@hms.local", "Dr. Kavita Iyer",
            UserPortalType.Staff, [doctorRoleId], h1.Id, b1.Id, deptOrtho.Id);

        var admin1Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p4_admin_h1", "StrongPass@2026!");
        var admin2Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p4_admin_h2", "StrongPass@2026!");
        var recepClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p4_recep_h1", "StrongPass@2026!");
        var docCardClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p4_doc_card", "StrongPass@2026!");
        var docOrthoClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p4_doc_ortho", "StrongPass@2026!");

        // Create Active Doctor (Cardiology at b1 ONLY), Inactive Doctor, and 5 Patients
        var doc1 = await CreateDoctorAsync(admin1Client, h1.Id, b1.Id, deptCard.Id, "P4-MCI-001", "Dr. Vikram Joshi", "vikram@p4.hms.local");
        var docInactive = await CreateDoctorAsync(admin1Client, h1.Id, b1.Id, deptCard.Id, "P4-MCI-002", "Dr. Retired", "retired@p4.hms.local");
        var deactDoc = await admin1Client.PatchAsJsonAsync($"/api/v1/doctors/{docInactive.Id}/status", new EntityStatusUpdateRequest(false));
        deactDoc.StatusCode.Should().Be(HttpStatusCode.OK);

        var p1 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Aarav Mehta", "9911000001");
        var p2 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Sneha Kulkarni", "9911000002");
        var p3 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Rohan Kapoor", "9911000003");
        var p4 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Neha Bhatia", "9911000004");
        var p5 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Karan Malhotra", "9911000005");
        var pInactive = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Inactive Patient", "9911000006");
        var deactPat = await recepClient.PatchAsJsonAsync($"/api/v1/patients/{pInactive.Id}/status", new EntityStatusUpdateRequest(false));
        deactPat.StatusCode.Should().Be(HttpStatusCode.OK);

        // 1. DOCTOR AVAILABILITY MANAGEMENT & OVERLAP PREVENTION
        // Configure Monday 09:00-17:00, break 13:00-14:00, 30-min slots
        var availResp = await admin1Client.PostAsJsonAsync("/api/v1/doctor-availability", new CreateDoctorAvailabilityRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DoctorId = doc1.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            BreakStartTime = new TimeOnly(13, 0),
            BreakEndTime = new TimeOnly(14, 0),
            SlotDurationMinutes = 30
        });
        availResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var avail = (await availResp.Content.ReadFromJsonAsync<ApiResponse<DoctorAvailabilityDto>>())!.Data!;

        // Overlapping Monday schedule rejected
        var overlapAvail = await admin1Client.PostAsJsonAsync("/api/v1/doctor-availability", new CreateDoctorAvailabilityRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DoctorId = doc1.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(12, 0),
            EndTime = new TimeOnly(15, 0),
            SlotDurationMinutes = 30
        });
        overlapAvail.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Unauthorized branch location (doc1 is not assigned to b1Other) rejected
        var wrongBranchAvail = await admin1Client.PostAsJsonAsync("/api/v1/doctor-availability", new CreateDoctorAvailabilityRequest
        {
            HospitalId = h1.Id,
            BranchId = b1Other.Id,
            DoctorId = doc1.Id,
            DayOfWeek = DayOfWeek.Tuesday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0),
            SlotDurationMinutes = 30
        });
        wrongBranchAvail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Update Monday schedule end time to 18:00
        var updAvail = await admin1Client.PutAsJsonAsync($"/api/v1/doctor-availability/{avail.Id}", new UpdateDoctorAvailabilityRequest
        {
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(18, 0),
            BreakStartTime = new TimeOnly(13, 0),
            BreakEndTime = new TimeOnly(14, 0),
            SlotDurationMinutes = 30,
            IsActive = true
        });
        updAvail.StatusCode.Should().Be(HttpStatusCode.OK);

        // Record Leave period on Monday 2026-12-21 10:00-11:30 local
        var mondayTarget = new DateOnly(2026, 12, 21); // Dec 21, 2026 is a Monday
        var nextMonday = mondayTarget.AddDays(7);      // Dec 28, 2026
        var leaveResp = await admin1Client.PostAsJsonAsync("/api/v1/doctor-availability/unavailable", new CreateDoctorUnavailablePeriodRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DoctorId = doc1.Id,
            StartDateTimeLocal = new DateTime(2026, 12, 21, 10, 0, 0),
            EndDateTimeLocal = new DateTime(2026, 12, 21, 11, 30, 0),
            PeriodType = DoctorUnavailablePeriodType.Leave,
            Reason = "Medical Board Meeting"
        });
        leaveResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Query live slots -> Break and Leave reasons reflect reality
        var slotsResp = await recepClient.GetAsync($"/api/v1/doctor-availability/slots?hospitalId={h1.Id}&branchId={b1.Id}&doctorId={doc1.Id}&date={mondayTarget:yyyy-MM-dd}");
        slotsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var slots = (await slotsResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<DoctorSlotDto>>>())!.Data!;
        slots.Should().Contain(s => s.StartTime == new TimeOnly(9, 0) && s.IsAvailable);
        slots.Should().Contain(s => s.StartTime == new TimeOnly(10, 0) && !s.IsAvailable && s.UnavailableReason!.Contains("Leave"));
        slots.Should().Contain(s => s.StartTime == new TimeOnly(13, 0) && !s.IsAvailable && s.UnavailableReason!.Contains("Break"));

        // 2. APPOINTMENT BOOKING & CONFLICT PREVENTION
        var bookValidResp = await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptCard.Id,
            DoctorId = doc1.Id,
            PatientId = p1.Id,
            AppointmentDate = mondayTarget,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(9, 30),
            ReasonForVisit = "Chest tightness"
        });
        bookValidResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var apt1 = (await bookValidResp.Content.ReadFromJsonAsync<ApiResponse<AppointmentDto>>())!.Data!;
        apt1.AppointmentNumber.Should().StartWith("P4HOSP1-APT-");

        // Invalid Patient (404), Inactive Patient (400), Invalid Doctor (404), Inactive Doctor (400)
        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = Guid.NewGuid(),
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(15, 0), EndTime = new TimeOnly(15, 30)
        })).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = pInactive.Id,
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(15, 0), EndTime = new TimeOnly(15, 30)
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = Guid.NewGuid(), PatientId = p2.Id,
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(15, 0), EndTime = new TimeOnly(15, 30)
        })).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = docInactive.Id, PatientId = p2.Id,
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(15, 0), EndTime = new TimeOnly(15, 30)
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Outside Availability (Sunday 2026-12-20 or after 18:00) -> 409 Conflict
        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = p2.Id,
            AppointmentDate = new DateOnly(2026, 12, 20), StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(10, 30)
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // During Break (13:00-13:30) -> 409 Conflict
        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = p2.Id,
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(13, 30)
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // During Leave (10:00-10:30 on Dec 21) -> 409 Conflict
        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = p2.Id,
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(10, 30)
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Double-booking exact slot & partial overlap (09:00-09:30 / 09:15-09:45) -> 409 Conflict
        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = p2.Id,
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(9, 30)
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = p2.Id,
            AppointmentDate = mondayTarget, StartTime = new TimeOnly(9, 15), EndTime = new TimeOnly(9, 45)
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Concurrent booking prevention: 4 simultaneous requests for 09:30-10:00 -> ONLY 1 Created, 3 Conflict!
        var racePatients = new[] { p2.Id, p3.Id, p4.Id, p5.Id };
        var raceTasks = racePatients.Select(pid =>
            recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
            {
                HospitalId = h1.Id,
                BranchId = b1.Id,
                DepartmentId = deptCard.Id,
                DoctorId = doc1.Id,
                PatientId = pid,
                AppointmentDate = mondayTarget,
                StartTime = new TimeOnly(9, 30),
                EndTime = new TimeOnly(10, 0)
            })).ToArray();
        var raceResponses = await Task.WhenAll(raceTasks);
        raceResponses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        raceResponses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(3);

        // Confirm, Reschedule (preserves old as Cancelled & creates new), Invalid status transition, and Cross-Hospital isolation
        var confirmResp = await recepClient.PostAsJsonAsync($"/api/v1/appointments/{apt1.Id}/confirm", new AppointmentActionRequest { Remarks = "Confirmed over phone" });
        confirmResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Cross-hospital access denial: H2 admin cannot view or cancel H1 appointment
        (await admin2Client.GetAsync($"/api/v1/appointments/{apt1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.PostAsJsonAsync($"/api/v1/appointments/{apt1.Id}/cancel", new CancelAppointmentRequest { CancellationReason = "Unauthorized" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Reschedule apt1 -> 2026-12-28 09:00-09:30
        var reschedResp = await recepClient.PostAsJsonAsync($"/api/v1/appointments/{apt1.Id}/reschedule", new RescheduleAppointmentRequest
        {
            NewAppointmentDate = nextMonday,
            NewStartTime = new TimeOnly(9, 0),
            NewEndTime = new TimeOnly(9, 30),
            Reason = "Patient requested next week"
        });
        reschedResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var apt1Rescheduled = (await reschedResp.Content.ReadFromJsonAsync<ApiResponse<AppointmentDto>>())!.Data!;
        apt1Rescheduled.RescheduledFromAppointmentId.Should().Be(apt1.Id);
        apt1Rescheduled.AppointmentDate.Should().Be(nextMonday);

        // Verify old apt1 is now Cancelled and attempting Confirm on Cancelled throws 409 Conflict (invalid status transition)
        var oldAptDetail = (await (await recepClient.GetAsync($"/api/v1/appointments/{apt1.Id}")).Content.ReadFromJsonAsync<ApiResponse<AppointmentDetailDto>>())!.Data!;
        oldAptDetail.Appointment.Status.Should().Be(AppointmentStatus.Cancelled);
        oldAptDetail.StatusHistories.Should().HaveCountGreaterThanOrEqualTo(3);

        (await recepClient.PostAsJsonAsync($"/api/v1/appointments/{apt1.Id}/confirm", new AppointmentActionRequest()))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Book a clean appointment for Appointment->OPD Registration testing on Dec 21 14:00-14:30 for p1
        var aptForOpdResp = await recepClient.PostAsJsonAsync("/api/v1/appointments", new CreateAppointmentRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptCard.Id,
            DoctorId = doc1.Id,
            PatientId = p1.Id,
            AppointmentDate = mondayTarget,
            StartTime = new TimeOnly(14, 0),
            EndTime = new TimeOnly(14, 30),
            ReasonForVisit = "ECG Review"
        });
        aptForOpdResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var aptForOpd = (await aptForOpdResp.Content.ReadFromJsonAsync<ApiResponse<AppointmentDto>>())!.Data!;

        // 3. OPD REGISTRATION & QUEUE MANAGEMENT
        // Register appointment into OPD -> creates OpdRegistration + Token #1 on Dec 21 & transitions appointment to Arrived
        var opdAptResp = await recepClient.PostAsJsonAsync("/api/v1/opd/registrations", new CreateOpdRegistrationRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptCard.Id,
            DoctorId = doc1.Id,
            PatientId = p1.Id,
            AppointmentId = aptForOpd.Id,
            IsWalkIn = false,
            ChiefComplaint = "Palpitations and ECG follow-up"
        });
        opdAptResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var opdApt = (await opdAptResp.Content.ReadFromJsonAsync<ApiResponse<OpdRegistrationDto>>())!.Data!;
        opdApt.OpdNumber.Should().StartWith("P4HOSP1-OPD-");
        opdApt.TokenNumber.Should().Be(1);
        opdApt.AppointmentId.Should().Be(aptForOpd.Id);

        // Duplicate OPD registration for same appointment rejected -> 409 Conflict
        (await recepClient.PostAsJsonAsync("/api/v1/opd/registrations", new CreateOpdRegistrationRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = p1.Id,
            AppointmentId = aptForOpd.Id, IsWalkIn = false
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Walk-in OPD registration for P1 today + Duplicate active walk-in prevention for same patient/doctor today
        var walkIn1Resp = await recepClient.PostAsJsonAsync("/api/v1/opd/registrations", new CreateOpdRegistrationRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptCard.Id,
            DoctorId = doc1.Id,
            PatientId = p1.Id,
            IsWalkIn = true,
            ChiefComplaint = "Walk-in chest discomfort"
        });
        walkIn1Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var walkIn1 = (await walkIn1Resp.Content.ReadFromJsonAsync<ApiResponse<OpdRegistrationDto>>())!.Data!;
        walkIn1.IsWalkIn.Should().BeTrue();
        walkIn1.TokenNumber.Should().Be(1); // Token 1 on today's local date

        (await recepClient.PostAsJsonAsync("/api/v1/opd/registrations", new CreateOpdRegistrationRequest
        {
            HospitalId = h1.Id, BranchId = b1.Id, DepartmentId = deptCard.Id, DoctorId = doc1.Id, PatientId = p1.Id,
            IsWalkIn = true
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Concurrent Walk-In Queue Registrations for P3, P4, P5 -> ALL succeed with 3 UNIQUE tokens!
        var walkInRaceTasks = new[] { p3.Id, p4.Id, p5.Id }.Select(pid =>
            recepClient.PostAsJsonAsync("/api/v1/opd/registrations", new CreateOpdRegistrationRequest
            {
                HospitalId = h1.Id,
                BranchId = b1.Id,
                DepartmentId = deptCard.Id,
                DoctorId = doc1.Id,
                PatientId = pid,
                IsWalkIn = true,
                ChiefComplaint = "Routine cardiac checkup"
            })).ToArray();
        var walkInRaceResults = await Task.WhenAll(walkInRaceTasks);
        walkInRaceResults.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created);

        var createdWalkIns = new List<OpdRegistrationDto>();
        foreach (var r in walkInRaceResults)
        {
            createdWalkIns.Add((await r.Content.ReadFromJsonAsync<ApiResponse<OpdRegistrationDto>>())!.Data!);
        }
        var tokens = createdWalkIns.Select(w => w.TokenNumber!.Value).ToList();
        tokens.Distinct().Should().HaveCount(3);
        tokens.Should().NotContain(1);

        // Queue Operations: CallNext -> Skip -> Requeue -> StartConsultation -> History
        var callNextResp = await docCardClient.PostAsJsonAsync("/api/v1/opd/queue/call-next", new CallNextQueueRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptCard.Id,
            DoctorId = doc1.Id,
            QueueDate = walkIn1.VisitDate
        });
        callNextResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var called = (await callNextResp.Content.ReadFromJsonAsync<ApiResponse<OpdQueueItemDto?>>())!.Data!;
        called.Should().NotBeNull();
        called!.TokenNumber.Should().Be(1);
        called.Status.Should().Be(QueueStatus.Called);

        var skipResp = await docCardClient.PostAsJsonAsync($"/api/v1/opd/queue/{called.Id}/skip", new QueueActionRequest { Remarks = "Sending for vitals first" });
        skipResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await skipResp.Content.ReadFromJsonAsync<ApiResponse<OpdQueueItemDto>>())!.Data!.Status.Should().Be(QueueStatus.Skipped);

        var requeueResp = await docCardClient.PostAsJsonAsync($"/api/v1/opd/queue/{called.Id}/requeue", new QueueActionRequest { Remarks = "Patient ready" });
        requeueResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await requeueResp.Content.ReadFromJsonAsync<ApiResponse<OpdQueueItemDto>>())!.Data!.Status.Should().Be(QueueStatus.Waiting);

        var startQueueResp = await docCardClient.PostAsJsonAsync($"/api/v1/opd/queue/{called.Id}/start-consultation", new QueueActionRequest { Remarks = "Entered consultation cabin" });
        startQueueResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await startQueueResp.Content.ReadFromJsonAsync<ApiResponse<OpdQueueItemDto>>())!.Data!.Status.Should().Be(QueueStatus.InConsultation);

        var queueHistoryResp = await docCardClient.GetAsync($"/api/v1/opd/queue/{called.Id}/history");
        queueHistoryResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = (await queueHistoryResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<OpdQueueHistoryDto>>>())!.Data!;
        history.Select(h => h.ToStatus).Should().ContainInOrder(QueueStatus.Waiting, QueueStatus.Called, QueueStatus.Skipped, QueueStatus.Waiting, QueueStatus.InConsultation);

        // 4. CONSULTATIONS & CLINICAL AUTHORIZATION ISOLATION
        // Receptionist AND Hospital Administrator CANNOT create or view clinical consultations!
        (await recepClient.PostAsJsonAsync("/api/v1/consultations", new CreateConsultationRequest
        {
            OpdRegistrationId = walkIn1.Id,
            ChiefComplaint = "Unauthorized clinical write attempt"
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await admin1Client.PostAsJsonAsync("/api/v1/consultations", new CreateConsultationRequest
        {
            OpdRegistrationId = walkIn1.Id,
            ChiefComplaint = "Admin should not enter clinical notes"
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Department Isolation: Orthopedics Doctor CANNOT open/view Cardiology consultation
        (await docOrthoClient.PostAsJsonAsync("/api/v1/consultations", new CreateConsultationRequest
        {
            OpdRegistrationId = walkIn1.Id,
            ChiefComplaint = "Cross department clinical access attempt"
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Clinical Note Validation failure (invalid vitals)
        (await docCardClient.PostAsJsonAsync("/api/v1/consultations", new CreateConsultationRequest
        {
            OpdRegistrationId = walkIn1.Id,
            ChiefComplaint = "Chest tightness",
            Vitals = new UpsertConsultationVitalsRequest { TemperatureCelsius = 105m }
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Authorized Doctor Opens Consultation Draft, Updates, Completes, Locks & Views History
        var createConResp = await docCardClient.PostAsJsonAsync("/api/v1/consultations", new CreateConsultationRequest
        {
            OpdRegistrationId = walkIn1.Id,
            OpdQueueId = called.Id,
            ChiefComplaint = "Intermittent palpitations on exertion",
            Symptoms = "Mild shortness of breath",
            ClinicalObservations = "Alert, oriented",
            Vitals = new UpsertConsultationVitalsRequest
            {
                TemperatureCelsius = 36.8m,
                SystolicBp = 128,
                DiastolicBp = 82,
                PulseRate = 86,
                SpO2Percent = 98.5m,
                WeightKg = 72.4m,
                HeightCm = 175m
            }
        });
        createConResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var con = (await createConResp.Content.ReadFromJsonAsync<ApiResponse<ConsultationDto>>())!.Data!;
        con.ConsultationNumber.Should().StartWith("P4HOSP1-CON-");
        con.Status.Should().Be(ConsultationStatus.Draft);

        var completeResp = await docCardClient.PostAsJsonAsync($"/api/v1/consultations/{con.Id}/complete", new CompleteConsultationRequest
        {
            ChiefComplaint = con.ChiefComplaint,
            Symptoms = con.Symptoms,
            ClinicalObservations = con.ClinicalObservations,
            ExaminationNotes = "S1 S2 normal, no murmur detected",
            PreliminaryDiagnosis = "Benign palpitations - rule out arrhythmia",
            DoctorNotes = "Advise 12-lead ECG and hydration",
            Vitals = new UpsertConsultationVitalsRequest { TemperatureCelsius = 36.8m, SystolicBp = 128, DiastolicBp = 82, PulseRate = 86, SpO2Percent = 98.5m }
        });
        completeResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var completedCon = (await completeResp.Content.ReadFromJsonAsync<ApiResponse<ConsultationDto>>())!.Data!;
        completedCon.Status.Should().Be(ConsultationStatus.Completed);
        completedCon.CompletedAtUtc.Should().NotBeNull();

        // Editing a completed consultation must be blocked (409 Conflict)
        (await docCardClient.PutAsJsonAsync($"/api/v1/consultations/{con.Id}", new UpdateConsultationRequest
        {
            ChiefComplaint = "Altered after lock"
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Verify OPD Registration & Queue entry both finalized to Completed
        var finalQueueResp = await docCardClient.GetAsync($"/api/v1/opd/queue?hospitalId={h1.Id}&doctorId={doc1.Id}&queueDate={walkIn1.VisitDate:yyyy-MM-dd}");
        var finalQueue = (await finalQueueResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<OpdQueueItemDto>>>())!.Data!;
        finalQueue.Should().Contain(q => q.Id == called.Id && q.Status == QueueStatus.Completed);

        // Consultation History for P1 shows completed consultation; H2 admin or Ortho doctor denied
        var historyConResp = await docCardClient.GetAsync($"/api/v1/consultations/patient/{p1.Id}/history");
        historyConResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var conHistory = (await historyConResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ConsultationDto>>>())!.Data!;
        conHistory.Should().ContainSingle(c => c.Id == con.Id && c.Status == ConsultationStatus.Completed);

        (await admin2Client.GetAsync($"/api/v1/consultations/{con.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Verify Audit Logs captured Phase 4 workflows
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        (await db.AuditLogs.AnyAsync(a => a.Action == "DOCTOR_AVAILABILITY_CREATE")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "APPOINTMENT_CREATE")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "APPOINTMENT_RESCHEDULE")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "OPD_REGISTRATION_CREATE")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "CONSULTATION_COMPLETE")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "CROSS_DEPARTMENT_ACCESS_DENIED")).Should().BeTrue();
    }

    private async Task<HttpClient> CreateAuthedClientAsync(string loginRoute, string username, string password)
    {
        var client = _factory.CreateClient();
        var auth = await LoginAsync(client, loginRoute, username, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private async Task<HospitalDto> CreateHospitalAsync(HttpClient superClient, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            name, code, $"REG-{code}", $"LIC-{code}", "Multi-Specialty Hospital",
            "100 Health Ave", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000001", $"info@{code.ToLowerInvariant()}.hms.local"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;
    }

    private async Task<BranchDto> CreateBranchAsync(HttpClient superClient, Guid hospitalId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            hospitalId, name, code, "100 Health Ave", null, "Mumbai", "Maharashtra", "400001", "India",
            "9820000002", $"branch@{code.ToLowerInvariant()}.hms.local", true));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<BranchDto>>())!.Data!;
    }

    private async Task<DepartmentDto> CreateDepartmentAsync(HttpClient superClient, Guid hospitalId, Guid branchId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/departments", new CreateDepartmentRequest(
            hospitalId, branchId, name, code, "Clinical"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DepartmentDto>>())!.Data!;
    }

    private async Task<DoctorDto> CreateDoctorAsync(
        HttpClient client, Guid hospitalId, Guid branchId, Guid departmentId,
        string regNo, string fullName, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/doctors", new CreateDoctorRequest(
            hospitalId, branchId, null, null, fullName, "Male", new DateOnly(1980, 3, 12),
            "9833000001", email, regNo, "MBBS, MD", "Clinical Specialist", 10, 700m, 30, null,
            [new DoctorDepartmentAssignmentInput(departmentId, branchId, true)]));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DoctorDto>>())!.Data!;
    }

    private async Task<PatientDto> CreatePatientAsync(
        HttpClient client, Guid hospitalId, Guid branchId, string fullName, string contact)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/patients", new CreatePatientRequest(
            hospitalId, branchId, fullName, new DateOnly(1992, 4, 15), null, "Male", "B+",
            contact, $"{fullName.Replace(" ", ".").ToLowerInvariant()}@example.com", "General", "Walk-In",
            null, true, "12 Marine Drive", null, "Mumbai", "Maharashtra", "400020", "India",
            "Family Contact", "Parent", "9899000001"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!.Patient;
    }

    private async Task<UserDetailDto> CreateUserAsync(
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
