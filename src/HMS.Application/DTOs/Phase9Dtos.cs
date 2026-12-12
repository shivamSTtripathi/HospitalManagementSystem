using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

// ==================== Operation Theatre (OT) ====================

public sealed class OperatingTheatreDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string TheatreType { get; init; } = string.Empty;
    public OperatingTheatreStatus Status { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateOperatingTheatreRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TheatreType { get; set; } = "General Surgery";
}

public sealed class SurgeryScheduleDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public Guid OperatingTheatreId { get; init; }
    public string OperatingTheatreName { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public Guid? AdmissionId { get; init; }
    public Guid LeadSurgeonDoctorId { get; init; }
    public string SurgeonName { get; init; } = string.Empty;
    public Guid? AnesthetistDoctorId { get; init; }
    public string? AnesthetistName { get; init; }
    public string SurgeryNumber { get; init; } = string.Empty;
    public string ProcedureName { get; init; } = string.Empty;
    public DateTime ScheduledStartUtc { get; init; }
    public DateTime ScheduledEndUtc { get; init; }
    public string Priority { get; init; } = string.Empty;
    public SurgeryStatus Status { get; init; }
    public bool PreOpChecklistCompleted { get; init; }
    public bool ConsentSigned { get; init; }
    public string? AnesthesiaType { get; init; }
    public string? OperativeFindings { get; init; }
    public string? PostOpInstructions { get; init; }
}

public sealed class ScheduleSurgeryRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid OperatingTheatreId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid LeadSurgeonDoctorId { get; set; }
    public Guid? AnesthetistDoctorId { get; set; }
    public string ProcedureName { get; set; } = string.Empty;
    public DateTime ScheduledStartUtc { get; set; }
    public DateTime ScheduledEndUtc { get; set; }
    public string Priority { get; set; } = "Elective";
    public string? Notes { get; set; }
}

public sealed class CompletePreOpChecklistRequest
{
    public bool PreOpChecklistCompleted { get; set; } = true;
    public bool ConsentSigned { get; set; } = true;
    public string? AnesthesiaType { get; set; }
}

public sealed class CompleteSurgeryRequest
{
    public string? AnesthesiaNotes { get; set; }
    public string OperativeFindings { get; set; } = string.Empty;
    public string? PostOpInstructions { get; set; }
}

// ==================== Blood Bank ====================

public sealed class BloodDonorDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string DonorNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string BloodGroup { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public DateOnly? LastDonationDate { get; init; }
    public bool IsEligible { get; init; }
}

public sealed class CreateBloodDonorRequest
{
    public Guid HospitalId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string BloodGroup { get; set; } = "O+";
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = "Male";
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsEligible { get; set; } = true;
}

public sealed class BloodBagDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BagNumber { get; init; } = string.Empty;
    public string BloodGroup { get; init; } = string.Empty;
    public string ComponentType { get; init; } = string.Empty;
    public int VolumeMl { get; init; }
    public DateOnly ExpiryDate { get; init; }
    public BloodScreeningStatus ScreeningStatus { get; init; }
    public BloodBagStatus Status { get; init; }
}

public sealed class CollectBloodBagRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? BloodDonorId { get; set; }
    public string BagNumber { get; set; } = string.Empty;
    public string BloodGroup { get; set; } = "O+";
    public string ComponentType { get; set; } = "Whole Blood";
    public int VolumeMl { get; set; } = 350;
    public DateOnly ExpiryDate { get; set; }
}

public sealed class ScreenBloodBagRequest
{
    public BloodScreeningStatus ScreeningStatus { get; set; } = BloodScreeningStatus.SafeCleared;
}

public sealed class BloodTransfusionDto
{
    public Guid Id { get; init; }
    public string IssueNumber { get; init; } = string.Empty;
    public Guid BloodBagInventoryId { get; init; }
    public string BagNumber { get; init; } = string.Empty;
    public string BloodGroup { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string CrossMatchStatus { get; init; } = string.Empty;
    public DateTime IssuedAtUtc { get; init; }
}

public sealed class IssueBloodBagRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid BloodBagInventoryId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AdmissionId { get; set; }
    public string CrossMatchStatus { get; set; } = "Compatible";
    public string? Notes { get; set; }
}

// ==================== HR & Payroll ====================

public sealed class StaffLeaveDto
{
    public Guid Id { get; init; }
    public Guid StaffMemberId { get; init; }
    public string StaffName { get; init; } = string.Empty;
    public LeaveType LeaveType { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public int DaysCount { get; init; }
    public string Reason { get; init; } = string.Empty;
    public LeaveRequestStatus Status { get; init; }
    public string? DecidedBy { get; init; }
}

public sealed class ApplyStaffLeaveRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid StaffMemberId { get; set; }
    public LeaveType LeaveType { get; set; } = LeaveType.Casual;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class DecideStaffLeaveRequest
{
    public bool Approve { get; set; } = true;
    public string? DecisionNotes { get; set; }
}

public sealed class SalaryStructureDto
{
    public Guid Id { get; init; }
    public Guid StaffMemberId { get; init; }
    public string StaffName { get; init; } = string.Empty;
    public decimal BasicSalary { get; init; }
    public decimal HraAllowance { get; init; }
    public decimal MedicalAllowance { get; init; }
    public decimal OtherAllowances { get; init; }
    public decimal TaxDeduction { get; init; }
    public decimal PfDeduction { get; init; }
    public decimal NetMonthlyPay { get; init; }
}

public sealed class UpsertSalaryStructureRequest
{
    public Guid HospitalId { get; set; }
    public Guid StaffMemberId { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HraAllowance { get; set; }
    public decimal MedicalAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal TaxDeduction { get; set; }
    public decimal PfDeduction { get; set; }
    public DateOnly EffectiveFrom { get; set; }
}

public sealed class PayslipDto
{
    public Guid Id { get; init; }
    public Guid StaffMemberId { get; init; }
    public string StaffName { get; init; } = string.Empty;
    public int WorkingDays { get; init; }
    public int UnpaidLeaveDays { get; init; }
    public decimal GrossEarnings { get; init; }
    public decimal TotalDeductions { get; init; }
    public decimal NetPay { get; init; }
}

public sealed class PayrollRunDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string PayrollNumber { get; init; } = string.Empty;
    public int Year { get; init; }
    public int Month { get; init; }
    public PayrollRunStatus Status { get; init; }
    public decimal TotalGrossPay { get; init; }
    public decimal TotalDeductions { get; init; }
    public decimal TotalNetPay { get; init; }
    public DateTime ProcessedAtUtc { get; init; }
    public IReadOnlyList<PayslipDto> Payslips { get; init; } = [];
}

public sealed class RunPayrollRequest
{
    public Guid HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public int Year { get; set; } = DateTime.UtcNow.Year;
    public int Month { get; set; } = DateTime.UtcNow.Month;
}

// ==================== Ambulance, Maintenance & Facility ====================

public sealed class AmbulanceVehicleDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string VehicleNumber { get; init; } = string.Empty;
    public string VehicleType { get; init; } = string.Empty;
    public string? DriverName { get; init; }
    public AmbulanceStatus Status { get; init; }
    public int OdometerKm { get; init; }
}

public sealed class CreateAmbulanceVehicleRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleType { get; set; } = "ALS";
    public string? DriverName { get; set; }
    public string? DriverPhone { get; set; }
    public int OdometerKm { get; set; }
}

public sealed class AmbulanceTripDto
{
    public Guid Id { get; init; }
    public string TripNumber { get; init; } = string.Empty;
    public Guid AmbulanceVehicleId { get; init; }
    public string VehicleNumber { get; init; } = string.Empty;
    public string? PatientName { get; init; }
    public string PickupLocation { get; init; } = string.Empty;
    public string DropLocation { get; init; } = string.Empty;
    public AmbulanceTripStatus Status { get; init; }
    public int DistanceKm { get; init; }
}

public sealed class DispatchAmbulanceRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid AmbulanceVehicleId { get; set; }
    public Guid? PatientId { get; set; }
    public string PickupLocation { get; set; } = string.Empty;
    public string DropLocation { get; set; } = string.Empty;
    public string? EmergencyContact { get; set; }
    public string? Notes { get; set; }
}

public sealed class CompleteAmbulanceTripRequest
{
    public int DistanceKm { get; set; }
    public string? Notes { get; set; }
}

public sealed class FacilityEquipmentDto
{
    public Guid Id { get; init; }
    public string AssetCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public EquipmentStatus Status { get; init; }
    public DateOnly? NextMaintenanceDate { get; init; }
}

public sealed class CreateFacilityEquipmentRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Biomedical";
    public string? SerialNumber { get; set; }
    public DateOnly? NextMaintenanceDate { get; set; }
}

public sealed class MaintenanceTicketDto
{
    public Guid Id { get; init; }
    public string TicketNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public MaintenanceTicketStatus Status { get; init; }
    public DateTime ReportedAtUtc { get; init; }
    public string? ResolutionNotes { get; init; }
}

public sealed class CreateMaintenanceTicketRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? FacilityEquipmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "High";
}

public sealed class ResolveMaintenanceTicketRequest
{
    public string ResolutionNotes { get; set; } = string.Empty;
}

public sealed class BiomedicalWasteLogDto
{
    public Guid Id { get; init; }
    public string ManifestNumber { get; init; } = string.Empty;
    public string WasteCategory { get; init; } = string.Empty;
    public decimal WeightKg { get; init; }
    public DateTime CollectionDateUtc { get; init; }
    public string DisposedByVendor { get; init; } = string.Empty;
}

public sealed class CreateBiomedicalWasteLogRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public string WasteCategory { get; set; } = "Yellow - Infectious";
    public decimal WeightKg { get; set; }
    public string DisposedByVendor { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

// ==================== Telemedicine & Patient Portal ====================

public sealed class TelemedicineSessionDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string SessionNumber { get; init; } = string.Empty;
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public DateTime ScheduledStartUtc { get; init; }
    public TelemedicineSessionStatus Status { get; init; }
    public string VideoProvider { get; init; } = string.Empty;
    public string MeetingJoinUrl { get; init; } = string.Empty;
    public bool PatientConsentRecorded { get; init; }
    public string? ClinicalNotes { get; init; }
}

public sealed class ScheduleTelemedicineSessionRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime ScheduledStartUtc { get; set; }
    public bool PatientConsentRecorded { get; set; }
}

public sealed class CompleteTelemedicineSessionRequest
{
    public string ClinicalNotes { get; set; } = string.Empty;
}

public sealed class PatientFeedbackDto
{
    public Guid Id { get; init; }
    public int Rating { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Comments { get; init; } = string.Empty;
    public DateTime SubmittedAtUtc { get; init; }
}

public sealed class SubmitPatientFeedbackRequest
{
    public int Rating { get; set; } = 5;
    public string Category { get; set; } = "Care Quality";
    public string Comments { get; set; } = string.Empty;
}

public sealed class PatientPortalSummaryDto
{
    public Guid PatientId { get; init; }
    public Guid HospitalId { get; init; }
    public string RegistrationNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string BloodGroup { get; init; } = string.Empty;
    public string ContactNumber { get; init; } = string.Empty;
    public IReadOnlyList<AppointmentDto> Appointments { get; init; } = [];
    public IReadOnlyList<PrescriptionDto> Prescriptions { get; init; } = [];
    public IReadOnlyList<LabOrderDto> LabOrders { get; init; } = [];
    public IReadOnlyList<RadiologyOrderDto> RadiologyOrders { get; init; } = [];
    public IReadOnlyList<InvoiceDto> Invoices { get; init; } = [];
    public IReadOnlyList<TelemedicineSessionDto> TelemedicineSessions { get; init; } = [];
    public IReadOnlyList<PatientFeedbackDto> Feedbacks { get; init; } = [];
}
