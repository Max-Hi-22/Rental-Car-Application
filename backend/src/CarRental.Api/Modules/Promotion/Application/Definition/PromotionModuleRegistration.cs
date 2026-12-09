using CarRental.Api.Shared.Contracts;

namespace CarRental.Api.Modules.Promotion.Application.Definition;

public static class PromotionModuleRegistration
{
    public static IServiceCollection AddPromotionDefinitionModule(this IServiceCollection services)
    {
        services.AddScoped<PromotionDefinitionService>();
        services.AddScoped<IPromotionDefinitionReader>(sp => sp.GetRequiredService<PromotionDefinitionService>());
        return services;
    }
}
