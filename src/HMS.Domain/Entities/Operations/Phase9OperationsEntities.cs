using HMS.Domain.Common;
using HMS.Domain.Entities.Opd;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Operations;

public sealed class AmbulanceVehicle : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleType { get; set; } = "ALS";
    public string? DriverName { get; set; }
    public string? DriverPhone { get; set; }
    public AmbulanceStatus Status { get; set; } = AmbulanceStatus.Available;
    public int OdometerKm { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
}

public sealed class AmbulanceTrip : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid AmbulanceVehicleId { get; set; }
    public Guid? PatientId { get; set; }
    public string TripNumber { get; set; } = string.Empty;
    public string PickupLocation { get; set; } = string.Empty;
    public string DropLocation { get; set; } = string.Empty;
    public string? EmergencyContact { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DispatchedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int DistanceKm { get; set; }
    public AmbulanceTripStatus Status { get; set; } = AmbulanceTripStatus.Requested;
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public AmbulanceVehicle AmbulanceVehicle { get; set; } = null!;
    public Patient? Patient { get; set; }
}

public sealed class FacilityEquipment : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Biomedical";
    public string? SerialNumber { get; set; }
    public DateOnly? LastServiceDate { get; set; }
    public DateOnly? NextMaintenanceDate { get; set; }
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Operational;
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department? Department { get; set; }
}

public sealed class MaintenanceTicket : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? FacilityEquipmentId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "Medium";
    public MaintenanceTicketStatus Status { get; set; } = MaintenanceTicketStatus.Open;
    public DateTime ReportedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
    public string? ResolutionNotes { get; set; }
    public string? AssignedTo { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public FacilityEquipment? FacilityEquipment { get; set; }
}

public sealed class BiomedicalWasteLog : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public string ManifestNumber { get; set; } = string.Empty;
    public string WasteCategory { get; set; } = "Yellow - Infectious";
    public decimal WeightKg { get; set; }
    public DateTime CollectionDateUtc { get; set; } = DateTime.UtcNow;
    public string DisposedByVendor { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
}

public sealed class TelemedicineSession : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public string SessionNumber { get; set; } = string.Empty;
    public DateTime ScheduledStartUtc { get; set; }
    public TelemedicineSessionStatus Status { get; set; } = TelemedicineSessionStatus.Scheduled;
    public string VideoProvider { get; set; } = "HMS-WebRTC-Bridge";
    public string MeetingJoinUrl { get; set; } = string.Empty;
    public bool PatientConsentRecorded { get; set; }
    public string? ClinicalNotes { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Appointment? Appointment { get; set; }
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
}

public sealed class PatientFeedback : HospitalScopedEntity
{
    public Guid PatientId { get; set; }
    public int Rating { get; set; } = 5;
    public string Category { get; set; } = "Care Quality";
    public string Comments { get; set; } = string.Empty;
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;

    public Hospital Hospital { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
}
