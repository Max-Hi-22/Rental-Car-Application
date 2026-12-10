using CarRental.Api.Modules.Payment.Infrastructure;
using CarRental.Api.Shared.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.Api.Modules.Payment.Application;

public static class PaymentModuleRegistration
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services)
    {
        services.AddScoped<IPaymentQuoteService, PaymentQuoteService>();
        services.AddOptions<VnPayOptions>().BindConfiguration(VnPayOptions.SectionName)
            .PostConfigure<Microsoft.Extensions.Hosting.IHostEnvironment>((options, environment) =>
            {
                if (environment.EnvironmentName != Microsoft.Extensions.Hosting.Environments.Development)
                    options.EnableLocalSimulation = false;
            });
        services.AddHttpClient<IPaymentGateway, VnPayGateway>(client =>
            client.Timeout = TimeSpan.FromSeconds(15));
        services.AddScoped<PaymentSummaryService>();
        services.AddScoped<IDevelopmentPaymentProof, DevelopmentPaymentProof>();
        services.AddScoped<PaymentBookingService>();
        services.AddScoped<IPaymentBookingService>(sp =>
            sp.GetRequiredService<PaymentBookingService>());
        services.AddScoped<PaymentSessionService>();
        services.AddScoped<PaymentGatewayResultService>();
        services.AddHostedService<PaymentOutboxWorker>();
        services.AddScoped<PaymentRefundService>();
        services.AddScoped<PaymentRemainingService>();
        services.AddHostedService<PaymentCashWorker>();
        services.AddHostedService<LocalPaymentExpiryWorker>();
        services.AddScoped<PaymentQueryService>();
        services.AddHostedService<PaymentInboxWorker>();
        services.AddScoped<PaymentAdminService>();
        services.AddHostedService<PaymentReminderWorker>();
        services.AddHostedService<PaymentRefundWorker>();
        return services;
    }
}