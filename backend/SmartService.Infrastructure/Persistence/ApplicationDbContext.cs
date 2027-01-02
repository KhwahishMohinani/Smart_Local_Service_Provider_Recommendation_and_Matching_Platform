using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmartService.Domain.Addresses;
using SmartService.Domain.Entities;
using SmartService.Domain.Identity;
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

    public DbSet<ProviderProfileRevision> ProviderProfileRevisions => Set<ProviderProfileRevision>();

    public DbSet<ProviderRevisionCategory> ProviderRevisionCategories => Set<ProviderRevisionCategory>();

    public DbSet<ProviderRevisionService> ProviderRevisionServices => Set<ProviderRevisionService>();

    public DbSet<ProviderVerificationEvent> ProviderVerificationEvents => Set<ProviderVerificationEvent>();

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();

    public DbSet<ProviderWorkingHours> ProviderWorkingHours => Set<ProviderWorkingHours>();

    public DbSet<ProviderTimeOff> ProviderTimeOff => Set<ProviderTimeOff>();

    public DbSet<MatchCandidate> MatchCandidates => Set<MatchCandidate>();

    public DbSet<RequestOffer> RequestOffers => Set<RequestOffer>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<BookingStatusChange> BookingStatusChanges => Set<BookingStatusChange>();

    public DbSet<BookingRating> BookingRatings => Set<BookingRating>();

    public DbSet<EmailNotification> EmailNotifications => Set<EmailNotification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        ConfigureUsers(builder);
        ConfigureCatalogue(builder);
        ConfigureProviders(builder);
        ConfigureProviderReviews(builder);
        ConfigureAvailability(builder);
        ConfigureServiceRequests(builder);
        ConfigureMatching(builder);
        ConfigureBookings(builder);
        ConfigureEmailNotifications(builder);
        ConfigureUtcTimestamps(builder);
    }

    /// <summary>
    /// SQL Server returns DateTime values without a kind. Marking the ...Utc columns as UTC makes
    /// them serialize with a trailing Z. Local columns such as SlotStart are left alone.
    /// </summary>
    private static void ConfigureUtcTimestamps(ModelBuilder builder)
    {
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        var utcProperties = builder.Model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetProperties())
            .Where(property => property.Name.EndsWith("Utc", StringComparison.Ordinal)
                && (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?)));
        foreach (var property in utcProperties)
        {
            property.SetValueConverter(utcConverter);
        }
    }

    private static void ConfigureUsers(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName)
                .HasMaxLength(UserConstraints.FullNameMaxLength)
                .IsRequired();

            entity.Property(user => user.IsActive)
                .HasDefaultValue(true);

            ConfigurePostalAddress(entity);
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

            ConfigurePostalAddress(entity);

            entity.Property(profile => profile.Latitude)
                .HasPrecision(9, 6);

            entity.Property(profile => profile.Longitude)
                .HasPrecision(9, 6);

            entity.Property(profile => profile.GeocodePrecision)
                .HasMaxLength(32)
                .IsRequired();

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

            entity.Property(profile => profile.ProfileVersion)
                .IsConcurrencyToken();

            entity.Property(profile => profile.RejectionReason)
                .HasMaxLength(ProviderVerificationEvent.ReasonMaxLength);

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

    private static void ConfigureProviderReviews(ModelBuilder builder)
    {
        builder.Entity<ProviderProfileRevision>(entity =>
        {
            entity.Property(revision => revision.Status)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(revision => revision.FullName)
                .HasMaxLength(UserConstraints.FullNameMaxLength);

            entity.Property(revision => revision.BusinessName)
                .HasMaxLength(ProviderProfile.BusinessNameMaxLength)
                .IsRequired();

            ConfigurePostalAddress(entity);

            entity.Property(revision => revision.Latitude)
                .HasPrecision(9, 6);

            entity.Property(revision => revision.Longitude)
                .HasPrecision(9, 6);

            entity.Property(revision => revision.GeocodePrecision)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(revision => revision.IdentityDocumentType)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(revision => revision.IdentityDocumentNumber)
                .HasMaxLength(32);

            entity.Property(revision => revision.IdentityDocumentFileName)
                .HasMaxLength(ProviderProfile.IdentityDocumentFileNameMaxLength);

            entity.Property(revision => revision.IdentityDocumentContentType)
                .HasMaxLength(100);

            entity.Property(revision => revision.IdentityDocumentStoredName)
                .HasMaxLength(80);

            entity.HasOne(revision => revision.Provider)
                .WithOne(profile => profile.Revision)
                .HasForeignKey<ProviderProfileRevision>(revision => revision.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProviderRevisionCategory>(entity =>
        {
            entity.HasIndex(category => new { category.RevisionId, category.CategoryId })
                .IsUnique();

            entity.HasOne(category => category.Revision)
                .WithMany(revision => revision.Categories)
                .HasForeignKey(category => category.RevisionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(category => category.Category)
                .WithMany()
                .HasForeignKey(category => category.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProviderRevisionService>(entity =>
        {
            entity.Property(service => service.IndicativePrice)
                .HasPrecision(10, 2);

            entity.HasIndex(service => new { service.RevisionId, service.ServiceId })
                .IsUnique();

            entity.HasOne(service => service.Revision)
                .WithMany(revision => revision.Services)
                .HasForeignKey(service => service.RevisionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(service => service.Service)
                .WithMany()
                .HasForeignKey(service => service.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProviderVerificationEvent>(entity =>
        {
            entity.Property(change => change.Action)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(change => change.Reason)
                .HasMaxLength(ProviderVerificationEvent.ReasonMaxLength);

            entity.Property(change => change.ActorUserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(change => change.ActorName)
                .HasMaxLength(UserConstraints.FullNameMaxLength)
                .IsRequired();

            entity.HasOne(change => change.Provider)
                .WithMany(profile => profile.VerificationHistory)
                .HasForeignKey(change => change.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);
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

            ConfigurePostalAddress(entity);

            entity.Property(serviceRequest => serviceRequest.Latitude)
                .HasPrecision(9, 6);

            entity.Property(serviceRequest => serviceRequest.Longitude)
                .HasPrecision(9, 6);

            entity.Property(serviceRequest => serviceRequest.GeocodePrecision)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(serviceRequest => serviceRequest.Status)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(serviceRequest => serviceRequest.RowVersion)
                .IsRowVersion();

            entity.HasIndex(serviceRequest => serviceRequest.CustomerUserId);

            entity.HasIndex(serviceRequest => new { serviceRequest.Status, serviceRequest.MatchingDeadlineUtc });

            entity.HasOne(serviceRequest => serviceRequest.Service)
                .WithMany()
                .HasForeignKey(serviceRequest => serviceRequest.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAvailability(ModelBuilder builder)
    {
        builder.Entity<ProviderWorkingHours>(entity =>
        {
            entity.HasIndex(range => new { range.ProviderProfileId, range.DayOfWeek });

            entity.HasOne(range => range.ProviderProfile)
                .WithMany(profile => profile.WorkingHours)
                .HasForeignKey(range => range.ProviderProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProviderTimeOff>(entity =>
        {
            entity.Property(block => block.Reason)
                .HasMaxLength(200);

            entity.HasIndex(block => new { block.ProviderProfileId, block.EndsAt });

            entity.HasOne(block => block.ProviderProfile)
                .WithMany(profile => profile.TimeOff)
                .HasForeignKey(block => block.ProviderProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureMatching(ModelBuilder builder)
    {
        builder.Entity<MatchCandidate>(entity =>
        {
            entity.Property(candidate => candidate.DistanceKm)
                .HasPrecision(8, 2);

            entity.Property(candidate => candidate.Reasons)
                .HasMaxLength(1000);

            entity.Property(candidate => candidate.Status)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.HasIndex(candidate => new { candidate.ServiceRequestId, candidate.MatchingRound, candidate.Rank });

            entity.HasOne(candidate => candidate.ServiceRequest)
                .WithMany()
                .HasForeignKey(candidate => candidate.ServiceRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(candidate => candidate.ProviderProfile)
                .WithMany()
                .HasForeignKey(candidate => candidate.ProviderProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RequestOffer>(entity =>
        {
            entity.Property(offer => offer.Status)
                .HasConversion<string>()
                .HasMaxLength(32);

            // At most one provider holds a live offer for a request at any moment.
            entity.HasIndex(offer => offer.ServiceRequestId)
                .IsUnique()
                .HasFilter("[Status] = 'Offered'")
                .HasDatabaseName("IX_RequestOffers_ServiceRequestId_Live");

            entity.HasIndex(offer => new { offer.Status, offer.ExpiresAtUtc });

            entity.HasIndex(offer => new { offer.ProviderProfileId, offer.Status });

            entity.HasOne(offer => offer.ServiceRequest)
                .WithMany()
                .HasForeignKey(offer => offer.ServiceRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(offer => offer.ProviderProfile)
                .WithMany()
                .HasForeignKey(offer => offer.ProviderProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(offer => offer.MatchCandidate)
                .WithMany()
                .HasForeignKey(offer => offer.MatchCandidateId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureBookings(ModelBuilder builder)
    {
        builder.Entity<Booking>(entity =>
        {
            entity.Property(booking => booking.CustomerUserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(booking => booking.Price)
                .HasPrecision(10, 2);

            entity.Property(booking => booking.MatchReasons)
                .HasMaxLength(1000);

            entity.Property(booking => booking.Status)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(booking => booking.StartOtp)
                .HasMaxLength(4);

            entity.Property(booking => booking.PaymentStatus)
                .HasConversion<string>()
                .HasMaxLength(16);

            entity.Property(booking => booking.PaidByUserId)
                .HasMaxLength(450);

            // The database, not the application, guarantees a provider is never booked twice
            // for the same hour. Slots are fixed one-hour blocks on the hour, so equal starts
            // are the only way two bookings can overlap.
            entity.HasIndex(booking => new { booking.ProviderProfileId, booking.SlotStart })
                .IsUnique()
                .HasFilter("[Status] IN ('Accepted', 'InProgress')")
                .HasDatabaseName("IX_Bookings_ProviderProfileId_SlotStart_Active");

            entity.HasIndex(booking => booking.ServiceRequestId)
                .IsUnique()
                .HasFilter("[Status] IN ('Accepted', 'InProgress')")
                .HasDatabaseName("IX_Bookings_ServiceRequestId_Active");

            entity.HasIndex(booking => booking.CustomerUserId);

            entity.HasOne(booking => booking.ServiceRequest)
                .WithMany(serviceRequest => serviceRequest.Bookings)
                .HasForeignKey(booking => booking.ServiceRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(booking => booking.ProviderProfile)
                .WithMany()
                .HasForeignKey(booking => booking.ProviderProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(booking => booking.Service)
                .WithMany()
                .HasForeignKey(booking => booking.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BookingStatusChange>(entity =>
        {
            entity.Property(change => change.FromStatus)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(change => change.ToStatus)
                .HasConversion<string>()
                .HasMaxLength(32);

            entity.Property(change => change.ChangedByUserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.HasOne(change => change.Booking)
                .WithMany(booking => booking.StatusChanges)
                .HasForeignKey(change => change.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<BookingRating>(entity =>
        {
            entity.Property(rating => rating.CustomerUserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(rating => rating.Comment)
                .HasMaxLength(BookingRating.CommentMaxLength);

            entity.HasIndex(rating => rating.BookingId)
                .IsUnique();

            entity.HasIndex(rating => rating.ProviderProfileId);

            entity.HasOne(rating => rating.Booking)
                .WithOne(booking => booking.Rating)
                .HasForeignKey<BookingRating>(rating => rating.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rating => rating.ProviderProfile)
                .WithMany()
                .HasForeignKey(rating => rating.ProviderProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurePostalAddress<TEntity>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> entity)
        where TEntity : class, IPostalAddress
    {
        entity.Property(address => address.Country)
            .HasMaxLength(PostalAddress.CountryMaxLength)
            .IsRequired();

        entity.Property(address => address.State)
            .HasMaxLength(PostalAddress.StateMaxLength)
            .IsRequired();

        entity.Property(address => address.City)
            .HasMaxLength(PostalAddress.CityMaxLength)
            .IsRequired();

        entity.Property(address => address.PinCode)
            .HasMaxLength(PostalAddress.PinCodeLength)
            .IsRequired();

        entity.Property(address => address.Area)
            .HasMaxLength(PostalAddress.AreaMaxLength)
            .IsRequired();

        entity.Property(address => address.Road)
            .HasMaxLength(PostalAddress.RoadMaxLength)
            .IsRequired();

        entity.Property(address => address.Building)
            .HasMaxLength(PostalAddress.BuildingMaxLength)
            .IsRequired();

        entity.Property(address => address.Landmark)
            .HasMaxLength(PostalAddress.LandmarkMaxLength)
            .IsRequired();

        entity.Property(address => address.Address)
            .HasMaxLength(PostalAddress.AddressMaxLength)
            .IsRequired();
    }

    private static void ConfigureEmailNotifications(ModelBuilder builder)
    {
        builder.Entity<EmailNotification>(entity =>
        {
            entity.Property(notification => notification.Type)
                .HasConversion<string>()
                .HasMaxLength(40);

            entity.Property(notification => notification.Status)
                .HasConversion<string>()
                .HasMaxLength(16);

            entity.Property(notification => notification.RecipientUserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(notification => notification.LastError)
                .HasMaxLength(EmailNotification.LastErrorMaxLength);

            entity.HasIndex(notification => new { notification.Status, notification.NextAttemptAtUtc });

            entity.HasIndex(notification => new
            {
                notification.RecipientUserId,
                notification.Type,
                notification.ReferenceId
            });
        });
    }
}
