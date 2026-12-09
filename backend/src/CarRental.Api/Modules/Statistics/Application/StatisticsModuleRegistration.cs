using CarRental.Api.Modules.Statistics.Infrastructure.Overview;

namespace CarRental.Api.Modules.Statistics.Application
{
    public static class StatisticsModuleRegistration
    {
        public static IServiceCollection AddStatisticsModule(
            this IServiceCollection services)
        {
            services.AddScoped<BookingStatisticsReader>();
            services.AddScoped<BookingStatisticsDashboardReader>();

            return services;
        }
    }
}
