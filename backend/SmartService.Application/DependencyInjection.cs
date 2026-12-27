using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Auth;

namespace SmartService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
