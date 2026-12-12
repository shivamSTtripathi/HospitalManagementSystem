using HMS.Application.DTOs;

namespace HMS.Application.Interfaces;

public interface IOperationTheatreService
{
    Task<IReadOnlyList<OperatingTheatreDto>> GetTheatresAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<OperatingTheatreDto> CreateTheatreAsync(CreateOperatingTheatreRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SurgeryScheduleDto>> GetSurgeriesAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<SurgeryScheduleDto> ScheduleSurgeryAsync(ScheduleSurgeryRequest request, CancellationToken cancellationToken = default);
    Task<SurgeryScheduleDto> CompletePreOpChecklistAsync(Guid surgeryId, CompletePreOpChecklistRequest request, CancellationToken cancellationToken = default);
    Task<SurgeryScheduleDto> StartSurgeryAsync(Guid surgeryId, CancellationToken cancellationToken = default);
    Task<SurgeryScheduleDto> CompleteSurgeryAsync(Guid surgeryId, CompleteSurgeryRequest request, CancellationToken cancellationToken = default);
}

public interface IBloodBankService
{
    Task<IReadOnlyList<BloodDonorDto>> GetDonorsAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<BloodDonorDto> RegisterDonorAsync(CreateBloodDonorRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BloodBagDto>> GetBagsAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<BloodBagDto> CollectBagAsync(CollectBloodBagRequest request, CancellationToken cancellationToken = default);
    Task<BloodBagDto> ScreenBagAsync(Guid bagId, ScreenBloodBagRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BloodTransfusionDto>> GetTransfusionsAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<BloodTransfusionDto> IssueBagAsync(IssueBloodBagRequest request, CancellationToken cancellationToken = default);
}

public interface IHrPayrollService
{
    Task<IReadOnlyList<StaffLeaveDto>> GetLeaveRequestsAsync(Guid? hospitalId, Guid? staffMemberId, CancellationToken cancellationToken = default);
    Task<StaffLeaveDto> ApplyLeaveAsync(ApplyStaffLeaveRequest request, CancellationToken cancellationToken = default);
    Task<StaffLeaveDto> DecideLeaveAsync(Guid leaveId, DecideStaffLeaveRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalaryStructureDto>> GetSalaryStructuresAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<SalaryStructureDto> UpsertSalaryStructureAsync(UpsertSalaryStructureRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollRunDto>> GetPayrollRunsAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> RunPayrollAsync(RunPayrollRequest request, CancellationToken cancellationToken = default);
}

public interface IFacilityOperationsService
{
    Task<IReadOnlyList<AmbulanceVehicleDto>> GetVehiclesAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<AmbulanceVehicleDto> CreateVehicleAsync(CreateAmbulanceVehicleRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmbulanceTripDto>> GetTripsAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<AmbulanceTripDto> DispatchAmbulanceAsync(DispatchAmbulanceRequest request, CancellationToken cancellationToken = default);
    Task<AmbulanceTripDto> CompleteTripAsync(Guid tripId, CompleteAmbulanceTripRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacilityEquipmentDto>> GetEquipmentAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<FacilityEquipmentDto> CreateEquipmentAsync(CreateFacilityEquipmentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MaintenanceTicketDto>> GetTicketsAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<MaintenanceTicketDto> CreateTicketAsync(CreateMaintenanceTicketRequest request, CancellationToken cancellationToken = default);
    Task<MaintenanceTicketDto> ResolveTicketAsync(Guid ticketId, ResolveMaintenanceTicketRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BiomedicalWasteLogDto>> GetWasteLogsAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<BiomedicalWasteLogDto> RecordWasteLogAsync(CreateBiomedicalWasteLogRequest request, CancellationToken cancellationToken = default);
}

public interface ITelemedicineProviderAdapter
{
    string ProviderName { get; }
    (string JoinUrl, string RoomToken) ProvisionMeetingRoom(string sessionNumber, DateTime scheduledStartUtc);
}

public interface ITelemedicineAndPortalService
{
    Task<IReadOnlyList<TelemedicineSessionDto>> GetSessionsAsync(Guid? hospitalId, Guid? doctorId, CancellationToken cancellationToken = default);
    Task<TelemedicineSessionDto> ScheduleSessionAsync(ScheduleTelemedicineSessionRequest request, CancellationToken cancellationToken = default);
    Task<TelemedicineSessionDto> StartSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<TelemedicineSessionDto> CompleteSessionAsync(Guid sessionId, CompleteTelemedicineSessionRequest request, CancellationToken cancellationToken = default);

    Task<PatientPortalSummaryDto> GetOwnPortalSummaryAsync(CancellationToken cancellationToken = default);
    Task<PatientFeedbackDto> SubmitOwnFeedbackAsync(SubmitPatientFeedbackRequest request, CancellationToken cancellationToken = default);
    Task<TelemedicineSessionDto> RecordOwnSessionConsentAsync(Guid sessionId, CancellationToken cancellationToken = default);
}
