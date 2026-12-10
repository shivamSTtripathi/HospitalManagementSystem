using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

// ==================== Doctor Availability & Leave ====================

public sealed class DoctorAvailabilityDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public string HospitalTimeZoneId { get; init; } = "Asia/Kolkata";
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorCode { get; init; } = string.Empty;
    public string DoctorName { get; init; } = string.Empty;
    public DayOfWeek DayOfWeek { get; init; }
    public string DayName => DayOfWeek.ToString();
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public TimeOnly? BreakStartTime { get; init; }
    public TimeOnly? BreakEndTime { get; init; }
    public int SlotDurationMinutes { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class CreateDoctorAvailabilityRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DoctorId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public TimeOnly? BreakStartTime { get; set; }
    public TimeOnly? BreakEndTime { get; set; }
    public int SlotDurationMinutes { get; set; } = 15;
}

public sealed class UpdateDoctorAvailabilityRequest
{
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public TimeOnly? BreakStartTime { get; set; }
    public TimeOnly? BreakEndTime { get; set; }
    public int SlotDurationMinutes { get; set; } = 15;
    public bool IsActive { get; set; } = true;
}

public sealed class DoctorUnavailablePeriodDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid? BranchId { get; init; }
    public string? BranchName { get; init; }
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public string HospitalTimeZoneId { get; init; } = "Asia/Kolkata";
    public DateTime StartDateTimeUtc { get; init; }
    public DateTime EndDateTimeUtc { get; init; }
    public DateTime StartDateTimeLocal { get; init; }
    public DateTime EndDateTimeLocal { get; init; }
    public DoctorUnavailablePeriodType PeriodType { get; init; }
    public string Reason { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}

public sealed class CreateDoctorUnavailablePeriodRequest
{
    public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime StartDateTimeLocal { get; set; }
    public DateTime EndDateTimeLocal { get; set; }
    public DoctorUnavailablePeriodType PeriodType { get; set; } = DoctorUnavailablePeriodType.Leave;
    public string Reason { get; set; } = string.Empty;
}

public sealed class DoctorAvailabilityQuery
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DoctorId { get; set; }
    public DayOfWeek? DayOfWeek { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class AvailableSlotsQuery
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DoctorId { get; set; }
    public DateOnly Date { get; set; }
    public int? SlotDurationMinutes { get; set; }
}

public sealed class DoctorSlotDto
{
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public DateTime StartDateTimeUtc { get; init; }
    public DateTime EndDateTimeUtc { get; init; }
    public bool IsAvailable { get; init; }
    public string? UnavailableReason { get; init; }
}

// ==================== Appointments ====================

public sealed class AppointmentDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public string HospitalTimeZoneId { get; init; } = "Asia/Kolkata";
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorCode { get; init; } = string.Empty;
    public string DoctorName { get; init; } = string.Empty;
    public string Specialization { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public string PatientContactNumber { get; init; } = string.Empty;
    public string AppointmentNumber { get; init; } = string.Empty;
    public DateOnly AppointmentDate { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public DateTime StartDateTimeUtc { get; init; }
    public DateTime EndDateTimeUtc { get; init; }
    public string AppointmentType { get; init; } = string.Empty;
    public string ConsultationType { get; init; } = string.Empty;
    public string BookingSource { get; init; } = string.Empty;
    public AppointmentStatus Status { get; init; }
    public string? ReasonForVisit { get; init; }
    public string? Notes { get; init; }
    public string? CancellationReason { get; init; }
    public Guid? RescheduledFromAppointmentId { get; init; }
    public string? CreatedBy { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class AppointmentStatusHistoryDto
{
    public Guid Id { get; init; }
    public AppointmentStatus? FromStatus { get; init; }
    public AppointmentStatus ToStatus { get; init; }
    public string? ChangedBy { get; init; }
    public DateTime ChangedAtUtc { get; init; }
    public string? Remarks { get; init; }
}

public sealed class AppointmentDetailDto
{
    public AppointmentDto Appointment { get; init; } = null!;
    public IReadOnlyList<AppointmentStatusHistoryDto> StatusHistories { get; init; } = [];
    public Guid? OpdRegistrationId { get; init; }
    public string? OpdNumber { get; init; }
}

public sealed class AppointmentListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public AppointmentStatus? Status { get; set; }
    public string? AppointmentType { get; set; }
}

public sealed class CreateAppointmentRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string AppointmentType { get; set; } = "New Consultation";
    public string ConsultationType { get; set; } = "In-Person";
    public string BookingSource { get; set; } = "Staff";
    public string? ReasonForVisit { get; set; }
    public string? Notes { get; set; }
}

public sealed class UpdateAppointmentRequest
{
    public string AppointmentType { get; set; } = "New Consultation";
    public string ConsultationType { get; set; } = "In-Person";
    public string? ReasonForVisit { get; set; }
    public string? Notes { get; set; }
}

public sealed class RescheduleAppointmentRequest
{
    public DateOnly NewAppointmentDate { get; set; }
    public TimeOnly NewStartTime { get; set; }
    public TimeOnly NewEndTime { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public sealed class CancelAppointmentRequest
{
    public string CancellationReason { get; set; } = string.Empty;
}

public sealed class AppointmentActionRequest
{
    public string? Remarks { get; set; }
}

// ==================== OPD Registration & Queue ====================

public sealed class OpdRegistrationDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorCode { get; init; } = string.Empty;
    public string DoctorName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public string PatientGender { get; init; } = string.Empty;
    public int? PatientAgeYears { get; init; }
    public string PatientContactNumber { get; init; } = string.Empty;
    public Guid? AppointmentId { get; init; }
    public string? AppointmentNumber { get; init; }
    public string OpdNumber { get; init; } = string.Empty;
    public DateOnly VisitDate { get; init; }
    public DateTime RegistrationDateTimeUtc { get; init; }
    public bool IsWalkIn { get; init; }
    public OpdRegistrationStatus Status { get; init; }
    public string? ChiefComplaint { get; init; }
    public decimal ConsultationFee { get; init; }
    public string? Notes { get; init; }
    public Guid? QueueId { get; init; }
    public int? TokenNumber { get; init; }
    public QueueStatus? QueueStatus { get; init; }
    public Guid? ConsultationId { get; init; }
    public string? ConsultationNumber { get; init; }
    public ConsultationStatus? ConsultationStatus { get; init; }
}

public sealed class OpdRegistrationListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public DateOnly? VisitDate { get; set; }
    public OpdRegistrationStatus? Status { get; set; }
    public bool? IsWalkIn { get; set; }
}

public sealed class CreateOpdRegistrationRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public bool IsWalkIn { get; set; }
    public string? ChiefComplaint { get; set; }
    public string? Notes { get; set; }
    public int PriorityOrder { get; set; }
}

public sealed class OpdQueueItemDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorCode { get; init; } = string.Empty;
    public string DoctorName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public int? PatientAgeYears { get; init; }
    public string PatientGender { get; init; } = string.Empty;
    public Guid OpdRegistrationId { get; init; }
    public string OpdNumber { get; init; } = string.Empty;
    public DateOnly QueueDate { get; init; }
    public int TokenNumber { get; init; }
    public QueueStatus Status { get; init; }
    public int PriorityOrder { get; init; }
    public DateTime QueuedAtUtc { get; init; }
    public DateTime? CalledAtUtc { get; init; }
    public DateTime? ConsultationStartedAtUtc { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
    public string? CurrentRemarks { get; init; }
    public Guid? ConsultationId { get; init; }
    public ConsultationStatus? ConsultationStatus { get; init; }
}

public sealed class OpdQueueQuery
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? DoctorId { get; set; }
    public DateOnly? QueueDate { get; set; }
    public QueueStatus? Status { get; set; }
}

public sealed class OpdQueueHistoryDto
{
    public Guid Id { get; init; }
    public QueueStatus? FromStatus { get; init; }
    public QueueStatus ToStatus { get; init; }
    public string? ChangedBy { get; init; }
    public DateTime ChangedAtUtc { get; init; }
    public string? Remarks { get; init; }
}

public sealed class CallNextQueueRequest
{
    public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public DateOnly? QueueDate { get; set; }
    public string? Remarks { get; set; }
}

public sealed class QueueActionRequest
{
    public string? Remarks { get; set; }
}

// ==================== OPD Consultations ====================

public sealed class ConsultationVitalsDto
{
    public Guid Id { get; init; }
    public decimal? TemperatureCelsius { get; init; }
    public int? SystolicBp { get; init; }
    public int? DiastolicBp { get; init; }
    public int? PulseRate { get; init; }
    public int? RespiratoryRate { get; init; }
    public decimal? SpO2Percent { get; init; }
    public decimal? WeightKg { get; init; }
    public decimal? HeightCm { get; init; }
    public DateTime RecordedAtUtc { get; init; }
    public string? RecordedBy { get; init; }
}

public sealed class UpsertConsultationVitalsRequest
{
    public decimal? TemperatureCelsius { get; set; }
    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public int? PulseRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? SpO2Percent { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? HeightCm { get; set; }
}

public sealed class ConsultationDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorCode { get; init; } = string.Empty;
    public string DoctorName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientRegistrationNumber { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public string PatientGender { get; init; } = string.Empty;
    public int? PatientAgeYears { get; init; }
    public string? PatientBloodGroup { get; init; }
    public string PatientContactNumber { get; init; } = string.Empty;
    public Guid OpdRegistrationId { get; init; }
    public string OpdNumber { get; init; } = string.Empty;
    public Guid? AppointmentId { get; init; }
    public Guid? OpdQueueId { get; init; }
    public int? TokenNumber { get; init; }
    public string ConsultationNumber { get; init; } = string.Empty;
    public DateTime ConsultationDateUtc { get; init; }
    public string ChiefComplaint { get; init; } = string.Empty;
    public string? Symptoms { get; init; }
    public string? ClinicalObservations { get; init; }
    public string? ExaminationNotes { get; init; }
    public string? PreliminaryDiagnosis { get; init; }
    public string? DoctorNotes { get; init; }
    public ConsultationStatus Status { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
    public string? CompletedBy { get; init; }
    public ConsultationVitalsDto? Vitals { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class ConsultationListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public ConsultationStatus? Status { get; set; }
}

public sealed class CreateConsultationRequest
{
    public Guid OpdRegistrationId { get; set; }
    public Guid? OpdQueueId { get; set; }
    public string ChiefComplaint { get; set; } = string.Empty;
    public string? Symptoms { get; set; }
    public string? ClinicalObservations { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? PreliminaryDiagnosis { get; set; }
    public string? DoctorNotes { get; set; }
    public UpsertConsultationVitalsRequest? Vitals { get; set; }
}

public sealed class UpdateConsultationRequest
{
    public string ChiefComplaint { get; set; } = string.Empty;
    public string? Symptoms { get; set; }
    public string? ClinicalObservations { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? PreliminaryDiagnosis { get; set; }
    public string? DoctorNotes { get; set; }
    public UpsertConsultationVitalsRequest? Vitals { get; set; }
}

public sealed class CompleteConsultationRequest
{
    public string ChiefComplaint { get; set; } = string.Empty;
    public string? Symptoms { get; set; }
    public string? ClinicalObservations { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? PreliminaryDiagnosis { get; set; }
    public string? DoctorNotes { get; set; }
    public UpsertConsultationVitalsRequest? Vitals { get; set; }
}
