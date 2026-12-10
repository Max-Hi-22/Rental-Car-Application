using CarRental.Api.Modules.Statistics.Infrastructure.Overview;
using CarRental.Api.Shared.Contracts;

namespace CarRental.Api.Modules.Statistics.Application
{
    public static class StatisticsModuleRegistration
    {
        public static IServiceCollection AddStatisticsModule(
            this IServiceCollection services)
        {
            services.AddScoped<BookingStatisticsReader>();
            services.AddScoped<VehicleStatisticsReader>();
            services.AddScoped<BookingStatisticsDashboardReader>();
            services.AddScoped<IStatisticsReadModel, StatisticsReadModel>();

            return services;
        }
    }
}
