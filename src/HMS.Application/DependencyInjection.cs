using FluentValidation;
using HMS.Application.Interfaces;
using HMS.Application.Services;
using HMS.Application.Services.Phase3;
using HMS.Application.Services.Phase4;
using HMS.Application.Services.Phase5;
using HMS.Application.Services.Phase6;
using HMS.Application.Services.Phase7;
using HMS.Application.Services.Phase8;
using HMS.Application.Services.Phase9;
using Microsoft.Extensions.DependencyInjection;

namespace HMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<ISystemSettingService, SystemSettingService>();
        services.AddScoped<IFeatureFlagService, FeatureFlagService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ITenantScopeService, TenantScopeService>();
        services.AddScoped<IRolePermissionService, RolePermissionService>();
        services.AddScoped<IDashboardService, DashboardService>();

        // Phase 3 Services
        services.AddScoped<IMasterDataService, MasterDataService>();
        services.AddScoped<IHospitalService, HospitalService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IStaffService, StaffService>();
        services.AddScoped<IPatientService, PatientService>();

        // Phase 4 Services
        services.AddScoped<IDoctorAvailabilityService, DoctorAvailabilityService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IOpdService, OpdAndQueueService>();
        services.AddScoped<IConsultationService, ConsultationService>();

        // Phase 5 Services
        services.AddScoped<IClinicalEmrService, ClinicalEmrService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        services.AddScoped<IWardAndBedService, WardAndBedService>();
        services.AddScoped<IIpdAdmissionService, IpdAdmissionService>();
        services.AddScoped<INursingService, NursingService>();
        services.AddScoped<IEmergencyService, EmergencyService>();

        // Phase 6 Services (LIS & RIS)
        services.AddScoped<ILabService, LabService>();
        services.AddScoped<IRadiologyService, RadiologyService>();

        // Phase 7 Services (Pharmacy & Inventory)
        services.AddScoped<IPharmacyService, PharmacyService>();
        services.AddScoped<IInventoryService, InventoryService>();

        // Phase 8 Services (Billing, Insurance & Accounts)
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IInsuranceService, InsuranceService>();
        services.AddScoped<IAccountsService, AccountsService>();

        // Phase 9 Services (OT, Blood Bank, HR/Payroll, Operations, Telemedicine & Patient Portal)
        services.AddScoped<IOperationTheatreService, OperationTheatreService>();
        services.AddScoped<IBloodBankService, BloodBankService>();
        services.AddScoped<IHrPayrollService, HrPayrollService>();
        services.AddScoped<IFacilityOperationsService, FacilityOperationsService>();
        services.AddSingleton<ITelemedicineProviderAdapter, DefaultTelemedicineProviderAdapter>();
        services.AddScoped<ITelemedicineAndPortalService, TelemedicineAndPortalService>();

        return services;
    }
}
