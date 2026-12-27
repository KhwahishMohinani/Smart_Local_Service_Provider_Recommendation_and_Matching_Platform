using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Auth;
using SmartService.Application.Catalogue;
using SmartService.Application.Providers;

namespace SmartService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICatalogueService, CatalogueService>();
        services.AddScoped<IProviderProfileService, ProviderProfileService>();
        services.AddScoped<IProviderVerificationService, ProviderVerificationService>();
        return services;
    }
}
