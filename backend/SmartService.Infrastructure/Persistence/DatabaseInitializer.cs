using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SmartService.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync();
        await IdentitySeeder.SeedAsync(scope.ServiceProvider);
        await CatalogueSeeder.SeedAsync(scope.ServiceProvider);
        await ProviderSeeder.SeedAsync(scope.ServiceProvider);
    }
}
