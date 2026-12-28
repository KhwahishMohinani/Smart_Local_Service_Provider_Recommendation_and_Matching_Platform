using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Common.Time;
using SmartService.Application.Notifications;
using SmartService.Application.Providers;
using SmartService.Infrastructure.Email;
using SmartService.Infrastructure.Persistence;
using SmartService.Tests.Common;
using SmartService.Tests.Notifications;
using SmartService.Tests.Providers;

namespace SmartService.Tests.Auth;

public sealed class SmartServiceApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=SmartServiceAuthTests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

    /// <summary>
    /// Drives matching deadlines and request validation only. JWT lifetimes keep using real time.
    /// </summary>
    public ManualTimeProvider Clock { get; } = new();

    public FakeEmailSender Emails { get; } = new();

    public async Task DispatchEmailsAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IEmailDispatcher>().DispatchDueAsync(CancellationToken.None);
    }

    public static TimeZoneInfo PlatformTimeZone { get; } =
        TimeZoneInfo.FindSystemTimeZoneById(PlatformClock.DefaultTimeZoneId);

    public const string TestSigningKey = "test-only-signing-key-that-is-long-enough-for-hmac-sha256";

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.MigrateAsync();
        await IdentitySeeder.SeedRolesAsync(scope.ServiceProvider);
        await IdentitySeeder.SeedDemoUsersAsync(scope.ServiceProvider);
        await CatalogueSeeder.SeedAsync(scope.ServiceProvider);
        await ProviderSeeder.SeedAsync(scope.ServiceProvider);
    }

    public new async Task DisposeAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("Smtp:Enabled", "true");
        builder.UseSetting("Smtp:Username", "sender@example.com");
        builder.UseSetting("Smtp:Password", "test-only");
        builder.UseSetting("RateLimiting:PasswordResetPerMinute", "1000");
        builder.ConfigureServices(services =>
        {
            services.PostConfigure<EmailOptions>(options =>
            {
                options.BlockedDomains = [];
                options.AllowedRecipients = [];
            });
            ReplaceSingleton<IEmailSender>(services, Emails);
            ReplaceSingleton<IGeocodingService>(services, new FakeGeocodingService());
            ReplaceSingleton<IPlatformClock>(services, new PlatformClock(Clock, PlatformTimeZone));
        });
    }

    private static void ReplaceSingleton<TService>(IServiceCollection services, TService implementation)
        where TService : class
    {
        var existing = services.Where(descriptor => descriptor.ServiceType == typeof(TService)).ToArray();
        foreach (var descriptor in existing)
        {
            services.Remove(descriptor);
        }

        services.AddSingleton(implementation);
    }
}
