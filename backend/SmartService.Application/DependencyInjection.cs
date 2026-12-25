using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartService.Application.Auth;
using SmartService.Application.Catalogue;
using SmartService.Application.Providers;
using SmartService.Application.Recommendations;
using SmartService.Application.ServiceRequests;

namespace SmartService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICatalogueService, CatalogueService>();
        services.AddScoped<IProviderProfileService, ProviderProfileService>();
        services.AddScoped<IProviderVerificationService, ProviderVerificationService>();
        services.AddScoped<IServiceRequestService, ServiceRequestService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        return services;
    }
}
