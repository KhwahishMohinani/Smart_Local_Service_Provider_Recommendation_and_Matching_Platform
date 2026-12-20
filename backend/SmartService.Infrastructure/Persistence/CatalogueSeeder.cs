using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Domain.Entities;

namespace SmartService.Infrastructure.Persistence;

public static class CatalogueSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        if (!await dbContext.ServiceCategories.AnyAsync())
        {
            dbContext.ServiceCategories.AddRange(CreateCatalogue());
            await dbContext.SaveChangesAsync();
            return;
        }

        await BackfillPublishedPricesAsync(dbContext);
    }

    private static async Task BackfillPublishedPricesAsync(ApplicationDbContext dbContext)
    {
        var publishedPrices = CreateCatalogue()
            .SelectMany(category => category.Services.Select(service => new
            {
                CategoryName = category.Name,
                service.Name,
                service.CustomerPrice,
                service.KitDeduction
            }))
            .ToDictionary(item => $"{item.CategoryName}|{item.Name}", StringComparer.OrdinalIgnoreCase);

        var existingServices = await dbContext.Services
            .Include(service => service.Category)
            .Where(service => service.CustomerPrice <= 0)
            .ToListAsync();

        var hasChanges = false;
        foreach (var service in existingServices)
        {
            var key = $"{service.Category.Name}|{service.Name}";
            if (!publishedPrices.TryGetValue(key, out var publishedPrice))
            {
                continue;
            }

            service.CustomerPrice = publishedPrice.CustomerPrice;
            service.KitDeduction = publishedPrice.KitDeduction;
            hasChanges = true;
        }

        if (hasChanges)
        {
            await dbContext.SaveChangesAsync();
        }
    }

    private static IEnumerable<ServiceCategory> CreateCatalogue()
    {
        yield return CreateCategory(
            "Plumbing",
            "Water, drainage, and fixture repairs.",
            ("Tap Leakage", "Repair dripping or leaking taps.", 299m, 0m),
            ("Pipe Blockage", "Clear blocked household pipes.", 399m, 0m));

        yield return CreateCategory(
            "Electrical",
            "Home electrical installation and repair.",
            ("Switch Repair", "Repair faulty switches and sockets.", 249m, 0m),
            ("Fan Installation", "Install or replace ceiling fans.", 349m, 0m));

        yield return CreateCategory(
            "AC Repair",
            "Air conditioner diagnosis, service, and installation.",
            ("AC Not Cooling", "Diagnose and repair poor cooling.", 499m, 0m),
            ("AC Gas Refilling", "Refill refrigerant for AC units.", 899m, 0m),
            ("AC Installation", "Install a new AC unit.", 1499m, 0m));

        yield return CreateCategory(
            "Appliance Repair",
            "Repair of common household appliances.",
            ("Washing Machine Repair", "Repair washing machine faults.", 449m, 0m),
            ("Refrigerator Repair", "Repair refrigerator cooling issues.", 499m, 0m));

        yield return CreateCategory(
            "Cleaning",
            "Home and office cleaning services.",
            ("Home Deep Cleaning", "Deep clean rooms, kitchen, and bathrooms.", 1499m, 0m),
            ("Sofa Cleaning", "Clean fabric or leather sofas.", 799m, 0m));
    }

    private static ServiceCategory CreateCategory(
        string name,
        string description,
        params (string Name, string Description, decimal CustomerPrice, decimal KitDeduction)[] services)
    {
        return new ServiceCategory
        {
            Name = name,
            Description = description,
            IsActive = true,
            Services = services
                .Select(service => new Service
                {
                    Name = service.Name,
                    Description = service.Description,
                    CustomerPrice = service.CustomerPrice,
                    KitDeduction = service.KitDeduction,
                    IsActive = true
                })
                .ToList()
        };
    }
}
