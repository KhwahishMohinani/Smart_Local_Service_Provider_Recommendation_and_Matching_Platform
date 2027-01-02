using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartService.Application.Account;
using SmartService.Application.Addresses;
using SmartService.Application.AdminDirectory;
using SmartService.Application.Auth;
using SmartService.Application.Availability;
using SmartService.Application.Bookings;
using SmartService.Application.Catalogue;
using SmartService.Application.Common.Time;
using SmartService.Application.Dashboard;
using SmartService.Application.Matching;
using SmartService.Application.Notifications;
using SmartService.Application.Providers;
using SmartService.Application.Recommendations;
using SmartService.Application.ServiceRequests;

namespace SmartService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, string? timeZoneId = null)
    {
        services.TryAddSingleton(TimeProvider.System);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            string.IsNullOrWhiteSpace(timeZoneId) ? PlatformClock.DefaultTimeZoneId : timeZoneId);
        services.AddSingleton<IPlatformClock>(provider =>
            new PlatformClock(provider.GetRequiredService<TimeProvider>(), timeZone));

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IEmailNotificationService, EmailNotificationService>();
        services.AddSingleton<EmailTemplates>();
        services.AddScoped<IEmailComposer, EmailComposer>();
        services.AddScoped<IEmailDispatcher, EmailDispatcher>();
        services.AddScoped<IAccountProfileService, AccountProfileService>();
        services.AddScoped<ICatalogueService, CatalogueService>();
        services.AddScoped<IProviderProfileService, ProviderProfileService>();
        services.AddScoped<IProviderVerificationService, ProviderVerificationService>();
        services.AddScoped<IServiceRequestService, ServiceRequestService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IProviderAvailabilityService, ProviderAvailabilityService>();
        services.AddScoped<IProviderAvailabilityChecker, ProviderAvailabilityChecker>();
        services.AddScoped<AddressCoordinateRefresh>();
        services.AddScoped<IMatchingService, MatchingService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IBookingRatingService, BookingRatingService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IAdminDirectoryService, AdminDirectoryService>();
        return services;
    }
}
