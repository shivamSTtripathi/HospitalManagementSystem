using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Application.Interfaces;

public interface ILabService
{
    Task<IReadOnlyList<LabTestMasterDto>> GetTestsAsync(Guid? hospitalId, string? category, bool? isActive, CancellationToken cancellationToken = default);
    Task<LabTestMasterDto> CreateTestAsync(CreateLabTestMasterRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabTestProfileDto>> GetProfilesAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<LabTestProfileDto> CreateProfileAsync(CreateLabTestProfileRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<LabOrderDto>> GetOrdersAsync(LabOrderListQuery query, CancellationToken cancellationToken = default);
    Task<LabOrderDto> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LabOrderDto> CreateOrderAsync(CreateLabOrderRequest request, CancellationToken cancellationToken = default);
    Task<LabOrderDto> CollectSamplesAsync(Guid orderId, CollectLabSampleRequest? request, CancellationToken cancellationToken = default);
    Task<LabOrderItemDto> RejectSampleAsync(Guid orderItemId, RejectLabSampleRequest request, CancellationToken cancellationToken = default);
    Task<LabOrderItemDto> EnterResultAsync(Guid orderItemId, EnterLabResultRequest request, CancellationToken cancellationToken = default);
    Task<LabOrderItemDto> VerifyResultAsync(Guid orderItemId, CancellationToken cancellationToken = default);
    Task<LabOrderItemDto> ApproveResultAsync(Guid orderItemId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabCriticalAlertDto>> GetCriticalAlertsAsync(Guid? hospitalId, bool? isAcknowledged, CancellationToken cancellationToken = default);
    Task<LabCriticalAlertDto> AcknowledgeCriticalAlertAsync(Guid alertId, AcknowledgeCriticalAlertRequest? request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabPatientHistoryPointDto>> GetPatientHistoryAsync(Guid patientId, Guid? testMasterId, CancellationToken cancellationToken = default);
    Task<LabDashboardDto> GetDashboardAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
}

public interface IRadiologyService
{
    Task<IReadOnlyList<RadiologyServiceMasterDto>> GetServicesAsync(Guid? hospitalId, string? modality, bool? isActive, CancellationToken cancellationToken = default);
    Task<RadiologyServiceMasterDto> CreateServiceAsync(CreateRadiologyServiceRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<RadiologyOrderDto>> GetOrdersAsync(RadiologyOrderListQuery query, CancellationToken cancellationToken = default);
    Task<RadiologyOrderDto> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RadiologyOrderDto> CreateOrderAsync(CreateRadiologyOrderRequest request, CancellationToken cancellationToken = default);
    Task<RadiologyOrderDto> ScheduleOrderAsync(Guid orderId, ScheduleRadiologyOrderRequest request, CancellationToken cancellationToken = default);
    Task<RadiologyOrderDto> MarkImageAcquiredAsync(Guid orderId, AcquireRadiologyStudyRequest? request, CancellationToken cancellationToken = default);
    Task<RadiologyReportDto> UpsertReportDraftAsync(Guid orderId, UpsertRadiologyReportRequest request, CancellationToken cancellationToken = default);
    Task<RadiologyReportDto> VerifyReportAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<RadiologyReportDto> ApproveReportAsync(Guid orderId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Clean PACS / DICOM integration port decoupled from specific PACS server vendor implementations.
/// </summary>
public interface IPacsDicomAdapter
{
    Task<PacsStudyRegistrationResult> RegisterStudyAcquisitionAsync(
        string accessionNumber,
        string modality,
        string? externalStudyInstanceUid,
        CancellationToken cancellationToken = default);
}
