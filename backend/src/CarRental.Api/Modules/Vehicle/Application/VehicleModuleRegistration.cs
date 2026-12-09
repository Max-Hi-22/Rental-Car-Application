using CarRental.Api.Shared.Contracts;

namespace CarRental.Api.Modules.Vehicle.Application;

public static class VehicleModuleRegistration
{
    public static IServiceCollection AddVehicleModule(this IServiceCollection services)
    {
        services.AddScoped<VehicleBookingReader>();
        services.AddScoped<IVehicleBookingReader>(sp=>sp.GetRequiredService<VehicleBookingReader>());
        services.AddScoped<VehicleManagementService>();
        services.AddScoped<VehiclePublicService>();
        services.AddScoped<VehicleFileService>();
        services.AddHostedService<VehicleDocumentWorker>();
        return services;
    }
}
