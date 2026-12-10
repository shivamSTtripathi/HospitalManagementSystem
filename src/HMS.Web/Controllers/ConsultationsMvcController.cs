using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class ConsultationsController : Controller
{
    private readonly IConsultationService _consultationService;
    private readonly IOpdService _opdService;
    private readonly IHospitalService _hospitalService;
    private readonly IDoctorService _doctorService;

    public ConsultationsController(
        IConsultationService consultationService,
        IOpdService opdService,
        IHospitalService hospitalService,
        IDoctorService doctorService)
    {
        _consultationService = consultationService;
        _opdService = opdService;
        _hospitalService = hospitalService;
        _doctorService = doctorService;
    }

    [HttpGet]
    [HasPermission("OPD.Consultation.View")]
    public async Task<IActionResult> Index([FromQuery] ConsultationListQuery query, CancellationToken cancellationToken)
    {
        var result = await _consultationService.GetConsultationsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = query.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        return View(new ConsultationListViewModel { Query = query, Result = result, Hospitals = hospitals, Doctors = doctors });
    }

    [HttpGet]
    [HasPermission("OPD.Consultation.View")]
    public async Task<IActionResult> History(Guid patientId, CancellationToken cancellationToken)
    {
        var history = await _consultationService.GetPatientConsultationHistoryAsync(patientId, cancellationToken);
        ViewBag.PatientId = patientId;
        return View(history);
    }

    [HttpGet]
    [HasPermission("OPD.Consultation.View")]
    public async Task<IActionResult> Workspace(Guid? id, Guid? opdRegistrationId, CancellationToken cancellationToken)
    {
        if (id.HasValue)
        {
            var c = await _consultationService.GetConsultationByIdAsync(id.Value, cancellationToken);
            return View(MapToWorkspace(c));
        }

        if (!opdRegistrationId.HasValue)
            return RedirectToAction(nameof(Index));

        var reg = await _opdService.GetRegistrationByIdAsync(opdRegistrationId.Value, cancellationToken);
        if (reg.ConsultationId.HasValue)
        {
            var existing = await _consultationService.GetConsultationByIdAsync(reg.ConsultationId.Value, cancellationToken);
            return View(MapToWorkspace(existing));
        }

        return View(new ConsultationWorkspaceViewModel
        {
            OpdRegistrationId = reg.Id,
            OpdQueueId = reg.QueueId,
            OpdNumber = reg.OpdNumber,
            TokenNumber = reg.TokenNumber,
            HospitalName = reg.HospitalName,
            BranchName = reg.BranchName,
            DepartmentName = reg.DepartmentName,
            DoctorName = reg.DoctorName,
            PatientId = reg.PatientId,
            PatientRegistrationNumber = reg.PatientRegistrationNumber,
            PatientName = reg.PatientName,
            PatientGender = reg.PatientGender,
            PatientAgeYears = reg.PatientAgeYears,
            ChiefComplaint = reg.ChiefComplaint ?? string.Empty,
            Status = ConsultationStatus.Draft
        });
    }

    [HttpPost]
    [HasPermission("OPD.Consultation.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDraft(ConsultationWorkspaceViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Workspace", model);

        var vitals = BuildVitals(model);
        try
        {
            ConsultationDto saved;
            if (!model.ConsultationId.HasValue)
            {
                saved = await _consultationService.CreateOrOpenConsultationAsync(new CreateConsultationRequest
                {
                    OpdRegistrationId = model.OpdRegistrationId,
                    OpdQueueId = model.OpdQueueId,
                    ChiefComplaint = model.ChiefComplaint,
                    Symptoms = model.Symptoms,
                    ClinicalObservations = model.ClinicalObservations,
                    ExaminationNotes = model.ExaminationNotes,
                    PreliminaryDiagnosis = model.PreliminaryDiagnosis,
                    DoctorNotes = model.DoctorNotes,
                    Vitals = vitals
                }, cancellationToken);
            }
            else
            {
                saved = await _consultationService.UpdateConsultationAsync(model.ConsultationId.Value, new UpdateConsultationRequest
                {
                    ChiefComplaint = model.ChiefComplaint,
                    Symptoms = model.Symptoms,
                    ClinicalObservations = model.ClinicalObservations,
                    ExaminationNotes = model.ExaminationNotes,
                    PreliminaryDiagnosis = model.PreliminaryDiagnosis,
                    DoctorNotes = model.DoctorNotes,
                    Vitals = vitals
                }, cancellationToken);
            }

            TempData["Success"] = $"Consultation '{saved.ConsultationNumber}' draft saved.";
            return RedirectToAction(nameof(Workspace), new { id = saved.Id });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Workspace", model);
        }
    }

    [HttpPost]
    [HasPermission("OPD.Consultation.Complete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(ConsultationWorkspaceViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Workspace", model);

        var vitals = BuildVitals(model);
        try
        {
            Guid consultationId;
            if (!model.ConsultationId.HasValue)
            {
                var opened = await _consultationService.CreateOrOpenConsultationAsync(new CreateConsultationRequest
                {
                    OpdRegistrationId = model.OpdRegistrationId,
                    OpdQueueId = model.OpdQueueId,
                    ChiefComplaint = model.ChiefComplaint,
                    Symptoms = model.Symptoms,
                    ClinicalObservations = model.ClinicalObservations,
                    ExaminationNotes = model.ExaminationNotes,
                    PreliminaryDiagnosis = model.PreliminaryDiagnosis,
                    DoctorNotes = model.DoctorNotes,
                    Vitals = vitals
                }, cancellationToken);
                consultationId = opened.Id;
            }
            else
            {
                consultationId = model.ConsultationId.Value;
            }

            var completed = await _consultationService.CompleteConsultationAsync(consultationId, new CompleteConsultationRequest
            {
                ChiefComplaint = model.ChiefComplaint,
                Symptoms = model.Symptoms,
                ClinicalObservations = model.ClinicalObservations,
                ExaminationNotes = model.ExaminationNotes,
                PreliminaryDiagnosis = model.PreliminaryDiagnosis,
                DoctorNotes = model.DoctorNotes,
                Vitals = vitals
            }, cancellationToken);

            TempData["Success"] = $"Consultation '{completed.ConsultationNumber}' completed cleanly and queue finalized.";
            return RedirectToAction(nameof(Workspace), new { id = completed.Id });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Workspace", model);
        }
    }

    private static UpsertConsultationVitalsRequest? BuildVitals(ConsultationWorkspaceViewModel m)
    {
        if (!m.TemperatureCelsius.HasValue && !m.SystolicBp.HasValue && !m.DiastolicBp.HasValue &&
            !m.PulseRate.HasValue && !m.RespiratoryRate.HasValue && !m.SpO2Percent.HasValue &&
            !m.WeightKg.HasValue && !m.HeightCm.HasValue)
        {
            return null;
        }

        return new UpsertConsultationVitalsRequest
        {
            TemperatureCelsius = m.TemperatureCelsius,
            SystolicBp = m.SystolicBp,
            DiastolicBp = m.DiastolicBp,
            PulseRate = m.PulseRate,
            RespiratoryRate = m.RespiratoryRate,
            SpO2Percent = m.SpO2Percent,
            WeightKg = m.WeightKg,
            HeightCm = m.HeightCm
        };
    }

    private static ConsultationWorkspaceViewModel MapToWorkspace(ConsultationDto c) => new()
    {
        ConsultationId = c.Id,
        OpdRegistrationId = c.OpdRegistrationId,
        OpdQueueId = c.OpdQueueId,
        ConsultationNumber = c.ConsultationNumber,
        OpdNumber = c.OpdNumber,
        TokenNumber = c.TokenNumber,
        HospitalName = c.HospitalName,
        BranchName = c.BranchName,
        DepartmentName = c.DepartmentName,
        DoctorName = c.DoctorName,
        PatientId = c.PatientId,
        PatientRegistrationNumber = c.PatientRegistrationNumber,
        PatientName = c.PatientName,
        PatientGender = c.PatientGender,
        PatientAgeYears = c.PatientAgeYears,
        PatientBloodGroup = c.PatientBloodGroup,
        Status = c.Status,
        CompletedAtUtc = c.CompletedAtUtc,
        CompletedBy = c.CompletedBy,
        ChiefComplaint = c.ChiefComplaint,
        Symptoms = c.Symptoms,
        ClinicalObservations = c.ClinicalObservations,
        ExaminationNotes = c.ExaminationNotes,
        PreliminaryDiagnosis = c.PreliminaryDiagnosis,
        DoctorNotes = c.DoctorNotes,
        TemperatureCelsius = c.Vitals?.TemperatureCelsius,
        SystolicBp = c.Vitals?.SystolicBp,
        DiastolicBp = c.Vitals?.DiastolicBp,
        PulseRate = c.Vitals?.PulseRate,
        RespiratoryRate = c.Vitals?.RespiratoryRate,
        SpO2Percent = c.Vitals?.SpO2Percent,
        WeightKg = c.Vitals?.WeightKg,
        HeightCm = c.Vitals?.HeightCm
    };
}
