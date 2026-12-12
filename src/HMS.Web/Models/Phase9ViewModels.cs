using HMS.Application.DTOs;

namespace HMS.Web.Models;

public sealed class OtIndexViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<OperatingTheatreDto> Theatres { get; set; } = [];
    public IReadOnlyList<SurgeryScheduleDto> Surgeries { get; set; } = [];
}

public sealed class BloodBankIndexViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<BloodDonorDto> Donors { get; set; } = [];
    public IReadOnlyList<BloodBagDto> Bags { get; set; } = [];
    public IReadOnlyList<BloodTransfusionDto> Transfusions { get; set; } = [];
}

public sealed class HrPayrollIndexViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<StaffMemberDto> Staff { get; set; } = [];
    public IReadOnlyList<StaffLeaveDto> Leaves { get; set; } = [];
    public IReadOnlyList<SalaryStructureDto> Salaries { get; set; } = [];
    public IReadOnlyList<PayrollRunDto> PayrollRuns { get; set; } = [];
}

public sealed class FacilityOperationsIndexViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<AmbulanceVehicleDto> Vehicles { get; set; } = [];
    public IReadOnlyList<AmbulanceTripDto> Trips { get; set; } = [];
    public IReadOnlyList<FacilityEquipmentDto> Equipment { get; set; } = [];
    public IReadOnlyList<MaintenanceTicketDto> Tickets { get; set; } = [];
    public IReadOnlyList<BiomedicalWasteLogDto> WasteLogs { get; set; } = [];
}

public sealed class TelemedicineIndexViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<TelemedicineSessionDto> Sessions { get; set; } = [];
}
