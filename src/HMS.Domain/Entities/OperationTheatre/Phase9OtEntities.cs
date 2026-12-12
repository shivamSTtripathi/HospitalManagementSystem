using HMS.Domain.Common;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.OperationTheatre;

public sealed class OperatingTheatre : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TheatreType { get; set; } = "General Surgery";
    public OperatingTheatreStatus Status { get; set; } = OperatingTheatreStatus.Available;
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
}

public sealed class SurgerySchedule : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid OperatingTheatreId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid LeadSurgeonDoctorId { get; set; }
    public Guid? AnesthetistDoctorId { get; set; }
    public string SurgeryNumber { get; set; } = string.Empty;
    public string ProcedureName { get; set; } = string.Empty;
    public DateTime ScheduledStartUtc { get; set; }
    public DateTime ScheduledEndUtc { get; set; }
    public string Priority { get; set; } = "Elective";
    public SurgeryStatus Status { get; set; } = SurgeryStatus.Scheduled;
    public bool PreOpChecklistCompleted { get; set; }
    public bool ConsentSigned { get; set; }
    public string? AnesthesiaType { get; set; }
    public string? AnesthesiaNotes { get; set; }
    public string? OperativeFindings { get; set; }
    public string? PostOpInstructions { get; set; }
    public DateTime? ActualStartUtc { get; set; }
    public DateTime? ActualEndUtc { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public OperatingTheatre OperatingTheatre { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Admission? Admission { get; set; }
    public Doctor LeadSurgeonDoctor { get; set; } = null!;
    public Doctor? AnesthetistDoctor { get; set; }
}
