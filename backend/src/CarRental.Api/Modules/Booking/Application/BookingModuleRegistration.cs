using CarRental.Api.Modules.Booking.Infrastructure;
using CarRental.Api.Shared.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.Api.Modules.Booking.Application;

public static class BookingModuleRegistration
{
    public static IServiceCollection AddBookingModule(this IServiceCollection services)
    {
        services.AddScoped<IBookingOccupancyReader, BookingOccupancyReader>();
        services.AddScoped<BookingRequestService>();
        services.AddScoped<BookingOwnerService>();
        services.AddScoped<BookingReadService>();
        return services;
    }
}
