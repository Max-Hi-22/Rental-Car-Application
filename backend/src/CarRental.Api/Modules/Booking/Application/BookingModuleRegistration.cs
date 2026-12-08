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
        services.AddScoped<BookingLifecycleStore>();
        services.AddScoped<IBookingPaymentReader, BookingPaymentReader>();
        services.AddScoped<IBookingPaymentEventHandler, BookingAdvanceHandler>();
        services.AddScoped<BookingCancellationService>();
        services.AddScoped<BookingScheduledLifecycle>();
        services.AddHostedService<BookingLifecycleWorker>();
        return services;
    }
}
