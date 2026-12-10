using System.ComponentModel.DataAnnotations;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;

namespace HMS.Web.Models;

public sealed class DoctorAvailabilityIndexViewModel
{
    public DoctorAvailabilityQuery Query { get; set; } = new();
    public IReadOnlyList<DoctorAvailabilityDto> Availabilities { get; set; } = [];
    public IReadOnlyList<DoctorUnavailablePeriodDto> UnavailablePeriods { get; set; } = [];
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];

    public CreateDoctorAvailabilityInput CreateSchedule { get; set; } = new();
    public CreateDoctorUnavailableInput CreateUnavailable { get; set; } = new();
}

public sealed class CreateDoctorAvailabilityInput
{
    [Required] public Guid HospitalId { get; set; }
    [Required] public Guid BranchId { get; set; }
    [Required] public Guid DoctorId { get; set; }
    [Required] public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;
    [Required] public TimeOnly StartTime { get; set; } = new(9, 0);
    [Required] public TimeOnly EndTime { get; set; } = new(17, 0);
    public TimeOnly? BreakStartTime { get; set; } = new(13, 0);
    public TimeOnly? BreakEndTime { get; set; } = new(14, 0);
    [Range(5, 120)] public int SlotDurationMinutes { get; set; } = 15;
}

public sealed class CreateDoctorUnavailableInput
{
    [Required] public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    [Required] public Guid DoctorId { get; set; }
    [Required] public DateTime StartDateTimeLocal { get; set; } = DateTime.Today.AddDays(1).AddHours(9);
    [Required] public DateTime EndDateTimeLocal { get; set; } = DateTime.Today.AddDays(1).AddHours(17);
    [Required] public DoctorUnavailablePeriodType PeriodType { get; set; } = DoctorUnavailablePeriodType.Leave;
    [Required, MaxLength(300)] public string Reason { get; set; } = string.Empty;
}

public sealed class AppointmentListViewModel
{
    public AppointmentListQuery Query { get; set; } = new();
    public PagedResult<AppointmentDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
}

public sealed class AppointmentCalendarViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DoctorId { get; set; }
    public DateOnly WeekStartDate { get; set; }
    public DateOnly WeekEndDate { get; set; }
    public IReadOnlyList<AppointmentDto> Appointments { get; set; } = [];
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
}

public sealed class AppointmentBookViewModel
{
    [Required] public Guid HospitalId { get; set; }
    [Required] public Guid BranchId { get; set; }
    [Required] public Guid DepartmentId { get; set; }
    [Required] public Guid DoctorId { get; set; }
    [Required] public Guid PatientId { get; set; }
    [Required] public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
    [Required] public TimeOnly StartTime { get; set; } = new(9, 0);
    [Required] public TimeOnly EndTime { get; set; } = new(9, 15);
    [Required] public string AppointmentType { get; set; } = "New Consultation";
    [Required] public string ConsultationType { get; set; } = "In-Person";
    [MaxLength(500)] public string? ReasonForVisit { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }

    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> AppointmentTypes { get; set; } = [];
    public IReadOnlyList<MasterDataValueDto> ConsultationTypes { get; set; } = [];
    public IReadOnlyList<DoctorSlotDto> InitialSlots { get; set; } = [];
}

public sealed class AppointmentRescheduleViewModel
{
    public AppointmentDto Existing { get; set; } = null!;
    [Required] public DateOnly NewAppointmentDate { get; set; }
    [Required] public TimeOnly NewStartTime { get; set; }
    [Required] public TimeOnly NewEndTime { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    [Required, MaxLength(300)] public string Reason { get; set; } = string.Empty;
    [MaxLength(1000)] public string? Notes { get; set; }
    public IReadOnlyList<DoctorSlotDto> InitialSlots { get; set; } = [];
}

public sealed class OpdRegistrationListViewModel
{
    public OpdRegistrationListQuery Query { get; set; } = new();
    public PagedResult<OpdRegistrationDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
}

public sealed class OpdRegisterFormViewModel
{
    [Required] public Guid HospitalId { get; set; }
    [Required] public Guid BranchId { get; set; }
    [Required] public Guid DepartmentId { get; set; }
    [Required] public Guid DoctorId { get; set; }
    [Required] public Guid PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public string? AppointmentNumber { get; set; }
    public bool IsWalkIn { get; set; } = true;
    [Range(0, 100)] public int PriorityOrder { get; set; }
    [MaxLength(500)] public string? ChiefComplaint { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }

    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
}

public sealed class OpdQueueBoardViewModel
{
    public OpdQueueQuery Query { get; set; } = new();
    public IReadOnlyList<OpdQueueItemDto> Items { get; set; } = [];
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
}

public sealed class ConsultationListViewModel
{
    public ConsultationListQuery Query { get; set; } = new();
    public PagedResult<ConsultationDto> Result { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
}

public sealed class ConsultationWorkspaceViewModel
{
    public Guid? ConsultationId { get; set; }
    [Required] public Guid OpdRegistrationId { get; set; }
    public Guid? OpdQueueId { get; set; }
    public string? ConsultationNumber { get; set; }
    public string OpdNumber { get; set; } = string.Empty;
    public int? TokenNumber { get; set; }
    public string HospitalName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public string PatientRegistrationNumber { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public string PatientGender { get; set; } = string.Empty;
    public int? PatientAgeYears { get; set; }
    public string? PatientBloodGroup { get; set; }
    public ConsultationStatus Status { get; set; } = ConsultationStatus.Draft;
    public DateTime? CompletedAtUtc { get; set; }
    public string? CompletedBy { get; set; }

    [Required, MaxLength(1000)] public string ChiefComplaint { get; set; } = string.Empty;
    [MaxLength(2000)] public string? Symptoms { get; set; }
    [MaxLength(4000)] public string? ClinicalObservations { get; set; }
    [MaxLength(4000)] public string? ExaminationNotes { get; set; }
    [MaxLength(1000)] public string? PreliminaryDiagnosis { get; set; }
    [MaxLength(4000)] public string? DoctorNotes { get; set; }

    public decimal? TemperatureCelsius { get; set; }
    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public int? PulseRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? SpO2Percent { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? HeightCm { get; set; }
}
