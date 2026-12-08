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
        services.AddScoped<BookingReviewService>();
        services.AddScoped<IReviewSummaryReader>(sp => sp.GetRequiredService<BookingReviewService>());
        services.AddScoped<BookingExceptionService>();
        services.AddScoped<CarRental.Api.Modules.Promotion.Application.Redemption.PromotionRedemptionService>();
        services.AddScoped<IPromotionValidationService>(sp => sp.GetRequiredService<CarRental.Api.Modules.Promotion.Application.Redemption.PromotionRedemptionService>());
        services.AddScoped<IPromotionRedemptionService>(sp => sp.GetRequiredService<CarRental.Api.Modules.Promotion.Application.Redemption.PromotionRedemptionService>());
        services.AddHostedService<BookingNotificationWorker>();
        return services;
    }
}
