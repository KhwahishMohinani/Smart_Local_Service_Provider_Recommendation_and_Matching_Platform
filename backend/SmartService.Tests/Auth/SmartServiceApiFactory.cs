using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Infrastructure.Persistence;

namespace SmartService.Tests.Auth;

public sealed class SmartServiceApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=SmartServiceAuthTests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

    public const string TestSigningKey = "test-only-signing-key-that-is-long-enough-for-hmac-sha256";

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.MigrateAsync();
        await IdentitySeeder.SeedRolesAsync(scope.ServiceProvider);
        await IdentitySeeder.SeedDemoUsersAsync(scope.ServiceProvider);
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
    }
}
