using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SmartService.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, bool seedDemoUsers)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync();
        await IdentitySeeder.SeedRolesAsync(scope.ServiceProvider);
        await CatalogueSeeder.SeedAsync(scope.ServiceProvider);

        if (seedDemoUsers)
        {
            await IdentitySeeder.SeedDemoUsersAsync(scope.ServiceProvider);
            await ProviderSeeder.SeedAsync(scope.ServiceProvider);
        }
    }
}
