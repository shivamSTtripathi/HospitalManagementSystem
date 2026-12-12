using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Web.Models;

public sealed class LabIndexViewModel
{
    public LabOrderListQuery Query { get; set; } = new();
    public PagedResult<LabOrderDto> Orders { get; set; } = new();
    public LabDashboardDto Dashboard { get; set; } = new();
    public IReadOnlyList<LabCriticalAlertDto> OpenAlerts { get; set; } = [];
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<LabTestMasterDto> Tests { get; set; } = [];
    public IReadOnlyList<LabTestProfileDto> Profiles { get; set; } = [];
    public CreateLabOrderRequest CreateOrder { get; set; } = new();
}

public sealed class LabCatalogViewModel
{
    public Guid? HospitalId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<LabTestMasterDto> Tests { get; set; } = [];
    public IReadOnlyList<LabTestProfileDto> Profiles { get; set; } = [];
    public CreateLabTestMasterRequest CreateTest { get; set; } = new();
    public CreateLabTestProfileRequest CreateProfile { get; set; } = new();
}

public sealed class RadiologyIndexViewModel
{
    public RadiologyOrderListQuery Query { get; set; } = new();
    public PagedResult<RadiologyOrderDto> Orders { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<RadiologyServiceMasterDto> Services { get; set; } = [];
    public CreateRadiologyOrderRequest CreateOrder { get; set; } = new();
}

public sealed class RadiologyServicesViewModel
{
    public Guid? HospitalId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<RadiologyServiceMasterDto> Services { get; set; } = [];
    public CreateRadiologyServiceRequest CreateService { get; set; } = new();
}
