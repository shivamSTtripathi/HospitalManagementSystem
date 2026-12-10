using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Application.Interfaces;

public interface IDoctorAvailabilityService
{
    Task<IReadOnlyList<DoctorAvailabilityDto>> GetAvailabilitiesAsync(DoctorAvailabilityQuery query, CancellationToken cancellationToken = default);
    Task<DoctorAvailabilityDto> CreateAvailabilityAsync(CreateDoctorAvailabilityRequest request, CancellationToken cancellationToken = default);
    Task<DoctorAvailabilityDto> UpdateAvailabilityAsync(Guid id, UpdateDoctorAvailabilityRequest request, CancellationToken cancellationToken = default);
    Task DeleteAvailabilityAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DoctorUnavailablePeriodDto>> GetUnavailablePeriodsAsync(Guid hospitalId, Guid doctorId, DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken = default);
    Task<DoctorUnavailablePeriodDto> CreateUnavailablePeriodAsync(CreateDoctorUnavailablePeriodRequest request, CancellationToken cancellationToken = default);
    Task DeleteUnavailablePeriodAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DoctorSlotDto>> GetAvailableSlotsAsync(AvailableSlotsQuery query, CancellationToken cancellationToken = default);
}

public interface IAppointmentService
{
    Task<PagedResult<AppointmentDto>> GetAppointmentsAsync(AppointmentListQuery query, CancellationToken cancellationToken = default);
    Task<AppointmentDetailDto> GetAppointmentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> UpdateAppointmentAsync(Guid id, UpdateAppointmentRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> ConfirmAppointmentAsync(Guid id, AppointmentActionRequest? request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> MarkArrivedAsync(Guid id, AppointmentActionRequest? request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> MarkNoShowAsync(Guid id, AppointmentActionRequest? request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> CancelAppointmentAsync(Guid id, CancelAppointmentRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> RescheduleAppointmentAsync(Guid id, RescheduleAppointmentRequest request, CancellationToken cancellationToken = default);
}

public interface IOpdService
{
    Task<PagedResult<OpdRegistrationDto>> GetRegistrationsAsync(OpdRegistrationListQuery query, CancellationToken cancellationToken = default);
    Task<OpdRegistrationDto> GetRegistrationByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OpdRegistrationDto> CreateRegistrationAsync(CreateOpdRegistrationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpdQueueItemDto>> GetQueueAsync(OpdQueueQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OpdQueueHistoryDto>> GetQueueHistoryAsync(Guid queueId, CancellationToken cancellationToken = default);
    Task<OpdQueueItemDto?> CallNextPatientAsync(CallNextQueueRequest request, CancellationToken cancellationToken = default);
    Task<OpdQueueItemDto> StartConsultationFromQueueAsync(Guid queueId, QueueActionRequest? request, CancellationToken cancellationToken = default);
    Task<OpdQueueItemDto> SkipQueueEntryAsync(Guid queueId, QueueActionRequest? request, CancellationToken cancellationToken = default);
    Task<OpdQueueItemDto> RequeueSkippedEntryAsync(Guid queueId, QueueActionRequest? request, CancellationToken cancellationToken = default);
    Task<OpdQueueItemDto> CancelQueueEntryAsync(Guid queueId, QueueActionRequest? request, CancellationToken cancellationToken = default);
}

public interface IConsultationService
{
    Task<PagedResult<ConsultationDto>> GetConsultationsAsync(ConsultationListQuery query, CancellationToken cancellationToken = default);
    Task<ConsultationDto> GetConsultationByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ConsultationDto> CreateOrOpenConsultationAsync(CreateConsultationRequest request, CancellationToken cancellationToken = default);
    Task<ConsultationDto> UpdateConsultationAsync(Guid id, UpdateConsultationRequest request, CancellationToken cancellationToken = default);
    Task<ConsultationDto> CompleteConsultationAsync(Guid id, CompleteConsultationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConsultationDto>> GetPatientConsultationHistoryAsync(Guid patientId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Pushes real-time OPD queue changes to subscribed UI clients (implemented by SignalR in Web host).
/// </summary>
public interface IOpdQueueNotifier
{
    Task NotifyQueueChangedAsync(Guid hospitalId, Guid branchId, Guid doctorId, DateOnly queueDate, string eventType, CancellationToken cancellationToken = default);
}
