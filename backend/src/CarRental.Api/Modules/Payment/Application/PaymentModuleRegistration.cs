using CarRental.Api.Shared.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.Api.Modules.Payment.Application;

public static class PaymentModuleRegistration
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services)
    {
        services.AddScoped<IPaymentQuoteService, PaymentQuoteService>();
        return services;
    }
}