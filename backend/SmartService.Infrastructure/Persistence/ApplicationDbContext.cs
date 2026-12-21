using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmartService.Domain.Entities;
using SmartService.Infrastructure.Identity;

namespace SmartService.Infrastructure.Persistence;

public sealed class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();

    public DbSet<Service> Services => Set<Service>();

    public DbSet<ProviderProfile> ProviderProfiles => Set<ProviderProfile>();

    public DbSet<ProviderCategory> ProviderCategories => Set<ProviderCategory>();

    public DbSet<ProviderService> ProviderServices => Set<ProviderService>();

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        ConfigureUsers(builder);
        ConfigureCatalogue(builder);
        ConfigureProviders(builder);
        ConfigureServiceRequests(builder);
    }

    private static void ConfigureUsers(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(user => user.IsActive)
                .HasDefaultValue(true);
        });
    }

    private static void ConfigureCatalogue(ModelBuilder builder)
    {
        builder.Entity<ServiceCategory>(entity =>
        {
            entity.Property(category => category.Name)
                .HasMaxLength(ServiceCategory.NameMaxLength)
                .IsRequired();

            entity.Property(category => category.Description)
                .HasMaxLength(ServiceCategory.DescriptionMaxLength);

            entity.HasIndex(category => category.Name)
                .IsUnique();
        });

        builder.Entity<Service>(entity =>
        {
            entity.Property(service => service.Name)
                .HasMaxLength(Service.NameMaxLength)
                .IsRequired();

            entity.Property(service => service.Description)
                .HasMaxLength(Service.DescriptionMaxLength);

            entity.Property(service => service.CustomerPrice)
                .HasPrecision(10, 2);

            entity.HasIndex(service => new { service.CategoryId, service.Name })
                .IsUnique()
                .HasFilter("[IsActive] = 1");

            entity.HasOne(service => service.Category)
                .WithMany(category => category.Services)
                .HasForeignKey(service => service.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureProviders(ModelBuilder builder)
    {
        builder.Entity<ProviderProfile>(entity =>
        {
            entity.Property(profile => profile.UserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(profile => profile.BusinessName)
                .HasMaxLength(ProviderProfile.BusinessNameMaxLength)
                .IsRequired();

            entity.Property(profile => profile.Description)
                .HasMaxLength(ProviderProfile.DescriptionMaxLength)
                .IsRequired();

            entity.Property(profile => profile.Address)
                .HasMaxLength(ProviderProfile.AddressMaxLength)
                .IsRequired();

            entity.Property(profile => profile.Latitude)
                .HasPrecision(9, 6);

            entity.Property(profile => profile.Longitude)
                .HasPrecision(9, 6);

            entity.Property(profile => profile.ServiceRadiusKm)
                .HasPrecision(8, 2);

            entity.Property(profile => profile.AverageRating)
                .HasPrecision(3, 2);

            entity.Property(profile => profile.VerificationStatus)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(profile => profile.IdentityDocumentType)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(profile => profile.IdentityDocumentNumber)
                .HasMaxLength(32);

            entity.Property(profile => profile.IdentityDocumentFileName)
                .HasMaxLength(ProviderProfile.IdentityDocumentFileNameMaxLength);

            entity.Property(profile => profile.IdentityDocumentContentType)
                .HasMaxLength(100);

            entity.Property(profile => profile.IdentityDocumentStoredName)
                .HasMaxLength(80);

            entity.HasIndex(profile => profile.UserId)
                .IsUnique();
        });

        builder.Entity<ProviderCategory>(entity =>
        {
            entity.HasIndex(experience => new { experience.ProviderId, experience.CategoryId })
                .IsUnique();

            entity.HasOne(experience => experience.Provider)
                .WithMany(profile => profile.CategoryExperiences)
                .HasForeignKey(experience => experience.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(experience => experience.Category)
                .WithMany()
                .HasForeignKey(experience => experience.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProviderService>(entity =>
        {
            entity.Property(offeredService => offeredService.IndicativePrice)
                .HasPrecision(10, 2);

            entity.HasIndex(offeredService => new { offeredService.ProviderId, offeredService.ServiceId })
                .IsUnique();

            entity.HasOne(offeredService => offeredService.Provider)
                .WithMany(profile => profile.OfferedServices)
                .HasForeignKey(offeredService => offeredService.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(offeredService => offeredService.Service)
                .WithMany(service => service.ProviderServices)
                .HasForeignKey(offeredService => offeredService.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureServiceRequests(ModelBuilder builder)
    {
        builder.Entity<ServiceRequest>(entity =>
        {
            entity.Property(serviceRequest => serviceRequest.CustomerUserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(serviceRequest => serviceRequest.Description)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(serviceRequest => serviceRequest.Address)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(serviceRequest => serviceRequest.Latitude)
                .HasPrecision(9, 6);

            entity.Property(serviceRequest => serviceRequest.Longitude)
                .HasPrecision(9, 6);

            entity.Property(serviceRequest => serviceRequest.Budget)
                .HasPrecision(10, 2);

            entity.Property(serviceRequest => serviceRequest.Status)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.HasIndex(serviceRequest => serviceRequest.CustomerUserId);

            entity.HasOne(serviceRequest => serviceRequest.Service)
                .WithMany()
                .HasForeignKey(serviceRequest => serviceRequest.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
