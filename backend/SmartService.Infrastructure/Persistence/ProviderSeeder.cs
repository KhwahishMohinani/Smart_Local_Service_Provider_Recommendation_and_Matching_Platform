using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Providers;
using SmartService.Domain.Addresses;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;
using SmartService.Infrastructure.Identity;

namespace SmartService.Infrastructure.Persistence;

public static class ProviderSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var demoProvider = await userManager.FindByEmailAsync("provider@company.com");
        if (demoProvider is null)
        {
            return;
        }

        var existingProfile = await dbContext.ProviderProfiles
            .Include(profile => profile.CategoryExperiences)
            .Include(profile => profile.OfferedServices)
            .ThenInclude(offeredService => offeredService.Service)
            .Include(profile => profile.WorkingHours)
            .FirstOrDefaultAsync(profile => profile.UserId == demoProvider.Id);

        if (existingProfile is not null)
        {
            await BackfillDemoProfileAsync(services, dbContext, existingProfile);
            return;
        }

        var acServices = await dbContext.Services
            .Include(service => service.Category)
            .Where(service => service.Category.Name == "AC Repair")
            .ToListAsync();

        var profile = new ProviderProfile
        {
            UserId = demoProvider.Id,
            BusinessName = "CoolAir Services",
            Description = "Verified AC repair and installation for nearby homes.",
            Latitude = 26.2389m,
            Longitude = 73.0243m,
            GeocodePrecision = "suburb",
            ServiceRadiusKm = 15,
            VerificationStatus = VerificationStatus.Verified,
            AverageRating = 0,
            IsAvailable = true,
            IsActive = true,
            RateCardAcceptedAtUtc = DateTime.UtcNow,
            IdentityDocumentType = IdentityDocumentType.Aadhaar,
            IdentityDocumentNumber = "999988887777",
            CategoryExperiences =
            [
                new ProviderCategory
                {
                    CategoryId = acServices[0].CategoryId,
                    ExperienceYears = 6
                }
            ],
            OfferedServices = acServices
                .Select(service => new ProviderService
                {
                    ServiceId = service.Id,
                    IndicativePrice = service.CustomerPrice,
                    IsActive = true
                })
                .ToList(),
            WorkingHours = CreateDemoWorkingHours()
        };
        ApplyDemoAddress(profile);

        dbContext.ProviderProfiles.Add(profile);
        await dbContext.SaveChangesAsync();
        await EnsureDemoIdentityDocumentAsync(services, dbContext, profile);
    }

    private static async Task BackfillDemoProfileAsync(
        IServiceProvider services,
        ApplicationDbContext dbContext,
        ProviderProfile profile)
    {
        var hasChanges = false;

        foreach (var offeredService in profile.OfferedServices)
        {
            if (offeredService.Service.CustomerPrice > 0
                && offeredService.IndicativePrice != offeredService.Service.CustomerPrice)
            {
                offeredService.IndicativePrice = offeredService.Service.CustomerPrice;
                hasChanges = true;
            }
        }

        var offeredCategoryIds = profile.OfferedServices
            .Where(offeredService => offeredService.IsActive)
            .Select(offeredService => offeredService.Service.CategoryId)
            .Distinct()
            .ToArray();

        foreach (var categoryId in offeredCategoryIds)
        {
            if (profile.CategoryExperiences.Any(experience => experience.CategoryId == categoryId))
            {
                continue;
            }

            profile.CategoryExperiences.Add(new ProviderCategory
            {
                ProviderId = profile.Id,
                CategoryId = categoryId,
                ExperienceYears = 6
            });
            hasChanges = true;
        }

        if (profile.RateCardAcceptedAtUtc is null && profile.OfferedServices.Count > 0)
        {
            profile.RateCardAcceptedAtUtc = DateTime.UtcNow;
            hasChanges = true;
        }

        if (profile.IdentityDocumentType is null || string.IsNullOrWhiteSpace(profile.IdentityDocumentNumber))
        {
            profile.IdentityDocumentType = IdentityDocumentType.Aadhaar;
            profile.IdentityDocumentNumber = "999988887777";
            hasChanges = true;
        }

        if (profile.WorkingHours.Count == 0)
        {
            foreach (var range in CreateDemoWorkingHours())
            {
                profile.WorkingHours.Add(range);
            }

            hasChanges = true;
        }

        if (!PostalAddress.HasStructuredFields(profile))
        {
            ApplyDemoAddress(profile);
            hasChanges = true;
        }

        if (string.IsNullOrWhiteSpace(profile.GeocodePrecision))
        {
            profile.GeocodePrecision = "suburb";
            hasChanges = true;
        }

        if (hasChanges)
        {
            await dbContext.SaveChangesAsync();
        }

        await EnsureDemoIdentityDocumentAsync(services, dbContext, profile);
    }

    private static void ApplyDemoAddress(ProviderProfile profile)
    {
        profile.Country = PostalAddress.DefaultCountry;
        profile.State = "Rajasthan";
        profile.City = "Jodhpur";
        profile.PinCode = "342003";
        profile.Area = "Sardarpura";
        profile.Road = string.Empty;
        profile.Building = "CoolAir Services";
        profile.Landmark = string.Empty;
        profile.Address = PostalAddress.Format(profile);
    }

    private static List<ProviderWorkingHours> CreateDemoWorkingHours()
    {
        return Enum.GetValues<DayOfWeek>()
            .Select(day => new ProviderWorkingHours
            {
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(19, 0)
            })
            .ToList();
    }

    private static async Task EnsureDemoIdentityDocumentAsync(
        IServiceProvider services,
        ApplicationDbContext dbContext,
        ProviderProfile profile)
    {
        if (!string.IsNullOrWhiteSpace(profile.IdentityDocumentStoredName)
            && !string.IsNullOrWhiteSpace(profile.IdentityDocumentFileName))
        {
            return;
        }

        var documentStore = services.GetRequiredService<IIdentityDocumentStore>();
        await using var content = new MemoryStream(CreateDemoIdentityPdf());
        var storedName = await documentStore.SaveAsync(
            profile.Id,
            "coolair-aadhaar.pdf",
            content,
            CancellationToken.None);

        profile.IdentityDocumentType ??= IdentityDocumentType.Aadhaar;
        profile.IdentityDocumentNumber = string.IsNullOrWhiteSpace(profile.IdentityDocumentNumber)
            ? "999988887777"
            : profile.IdentityDocumentNumber;
        profile.IdentityDocumentFileName = "coolair-aadhaar.pdf";
        profile.IdentityDocumentContentType = "application/pdf";
        profile.IdentityDocumentStoredName = storedName;
        await dbContext.SaveChangesAsync();
    }

    private static byte[] CreateDemoIdentityPdf()
    {
        const string pdf =
            """
            %PDF-1.1
            1 0 obj<< /Type /Catalog /Pages 2 0 R >>endobj
            2 0 obj<< /Type /Pages /Kids [3 0 R] /Count 1 >>endobj
            3 0 obj<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 144] /Contents 4 0 R >>endobj
            4 0 obj<< /Length 55 >>stream
            BT /F1 12 Tf 20 100 Td (Demo identity document) Tj ET
            endstream
            endobj
            xref
            0 5
            trailer<< /Root 1 0 R /Size 5 >>
            startxref
            0
            %%EOF
            """;

        return System.Text.Encoding.ASCII.GetBytes(pdf);
    }
}
