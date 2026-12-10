using FluentValidation;
using HMS.Application.Interfaces;
using HMS.Application.Services;
using HMS.Application.Services.Phase3;
using HMS.Application.Services.Phase4;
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

        return services;
    }
}
