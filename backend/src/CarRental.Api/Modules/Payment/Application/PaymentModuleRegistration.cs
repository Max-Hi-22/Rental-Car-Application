using CarRental.Api.Shared.Contracts;
using Microsoft.Extensions.DependencyInjection;
using CarRental.Api.Modules.Payment.Infrastructure;

namespace CarRental.Api.Modules.Payment.Application;

public static class PaymentModuleRegistration
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services)
    {
        services.AddScoped<IPaymentQuoteService, PaymentQuoteService>();
        services.AddOptions<VnPayOptions>().BindConfiguration("VnPay");
        services.AddScoped<IPaymentGateway, VnPayGateway>();
        services.AddScoped<PaymentSummaryService>();
        return services;
    }
}