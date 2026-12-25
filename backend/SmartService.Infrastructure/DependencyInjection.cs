using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using SmartService.Application.Auth;
using SmartService.Application.Availability;
using SmartService.Application.Bookings;
using SmartService.Application.Catalogue;
using SmartService.Application.Matching;
using SmartService.Application.Providers;
using SmartService.Application.Recommendations;
using SmartService.Application.ServiceRequests;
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
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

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
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        AddJwtAuthentication(services, configuration);

        services.AddScoped<IIdentityAccountService, IdentityAccountService>();
        services.AddScoped<ICatalogueStore, CatalogueStore>();
        services.AddScoped<IProviderProfileStore, ProviderProfileStore>();
        services.AddScoped<IServiceRequestStore, ServiceRequestStore>();
        services.AddScoped<IRecommendationStore, RecommendationStore>();
        services.AddScoped<IAvailabilityStore, AvailabilityStore>();
        services.AddScoped<IMatchingStore, MatchingStore>();
        services.AddScoped<IBookingStore, BookingStore>();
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

    private static void AddJwtAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("JWT configuration is missing.");

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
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
