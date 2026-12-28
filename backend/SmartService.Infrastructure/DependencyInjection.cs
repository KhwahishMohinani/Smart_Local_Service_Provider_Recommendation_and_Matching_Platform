using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SmartService.Application.Account;
using SmartService.Application.AdminDirectory;
using SmartService.Application.Auth;
using SmartService.Application.Availability;
using SmartService.Application.Bookings;
using SmartService.Application.Catalogue;
using SmartService.Application.Dashboard;
using SmartService.Application.Matching;
using SmartService.Application.Notifications;
using SmartService.Application.Providers;
using SmartService.Application.Recommendations;
using SmartService.Application.ServiceRequests;
using SmartService.Infrastructure.Email;
using SmartService.Infrastructure.Geocoding;
using SmartService.Infrastructure.Identity;
using SmartService.Infrastructure.Persistence;

namespace SmartService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => options.HasUsableSigningKey(),
                $"Jwt:SigningKey must be set to a secret of at least {JwtOptions.MinimumSigningKeyBytes} bytes " +
                "(for example via the Jwt__SigningKey environment variable).")
            .ValidateOnStart();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = PasswordResetRules.TokenLifetime);

        AddJwtAuthentication(services);
        AddEmail(services, configuration);

        services.AddScoped<IIdentityAccountService, IdentityAccountService>();
        services.AddScoped<IPasswordResetStore, PasswordResetStore>();
        services.AddScoped<IAccountProfileStore, AccountProfileStore>();
        services.AddScoped<ICatalogueStore, CatalogueStore>();
        services.AddScoped<IProviderProfileStore, ProviderProfileStore>();
        services.AddScoped<IServiceRequestStore, ServiceRequestStore>();
        services.AddScoped<IRecommendationStore, RecommendationStore>();
        services.AddScoped<IAvailabilityStore, AvailabilityStore>();
        services.AddScoped<IMatchingStore, MatchingStore>();
        services.AddScoped<IBookingStore, BookingStore>();
        services.AddScoped<IBookingRatingStore, BookingRatingStore>();
        services.AddScoped<IAdminDashboardStore, AdminDashboardStore>();
        services.AddScoped<IAdminDirectoryStore, AdminDirectoryStore>();
        services.AddScoped<IIdentityDocumentStore, IdentityDocumentStore>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddHttpClient<IGeocodingService, NominatimGeocodingService>(client =>
        {
            client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SmartLocalService/1.0 (academic project)");
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        return services;
    }

    private static void AddEmail(IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .Validate(
                options => options.IsUsable(),
                "Smtp:Host, Smtp:Port, Smtp:Username and Smtp:Password must be set when Smtp:Enabled is true.")
            .ValidateOnStart();

        services
            .AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .Validate(options => options.HasUsableFrontendUrl(), "Email:FrontendUrl must be an absolute http or https URL.")
            .ValidateOnStart();

        services.AddSingleton(provider =>
            provider.GetRequiredService<IOptions<EmailOptions>>().Value
                .ToSettings(provider.GetRequiredService<IOptions<SmtpOptions>>().Value.Enabled));

        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IEmailOutbox, EmailOutbox>();
        services.AddScoped<IEmailContentStore, EmailContentStore>();
    }

    private static void AddJwtAuthentication(IServiceCollection services)
    {
        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IConfigureOptions<JwtBearerOptions>, JwtBearerSecurityStampValidator>());

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptionsAccessor) =>
            {
                var jwtOptions = jwtOptionsAccessor.Value;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });
    }
}
