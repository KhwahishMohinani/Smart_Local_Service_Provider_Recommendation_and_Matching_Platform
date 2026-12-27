using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Domain.Identity;
using SmartService.Infrastructure.Identity;

namespace SmartService.Infrastructure.Persistence;

public static class IdentitySeeder
{
    public const string DemoPassword = "P@55word12345";

    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var roleName in UserRoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    public static async Task SeedDemoUsersAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await EnsureUserAsync(userManager, "Platform Admin", "admin@company.com", "9000000001", UserRoleNames.Admin);
        await EnsureUserAsync(userManager, "Demo Provider", "provider@company.com", "9000000002", UserRoleNames.Provider);
        await EnsureUserAsync(userManager, "Demo Customer", "customer@company.com", "9000000003", UserRoleNames.Customer);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string fullName,
        string email,
        string mobileNumber,
        string role)
    {
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            // Demo users seeded before mobile numbers were added get one here.
            if (string.IsNullOrWhiteSpace(existingUser.PhoneNumber))
            {
                existingUser.PhoneNumber = mobileNumber;
                await userManager.UpdateAsync(existingUser);
            }

            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            PhoneNumber = mobileNumber,
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, DemoPassword);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed to seed {email}: {errors}");
        }

        await userManager.AddToRoleAsync(user, role);
    }
}
