using SmartService.Domain.Addresses;
using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

public sealed class ProviderProfile : IPostalAddress
{
    public const int BusinessNameMaxLength = 150;
    public const int DescriptionMaxLength = 1000;
    public const int AddressMaxLength = PostalAddress.AddressMaxLength;
    public const int IdentityDocumentFileNameMaxLength = 200;
    public const decimal ServiceRadiusMaxKm = 50m;

    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string BusinessName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Country { get; set; } = PostalAddress.DefaultCountry;

    public string State { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string PinCode { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;

    public string Road { get; set; } = string.Empty;

    public string Building { get; set; } = string.Empty;

    public string Landmark { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public string GeocodePrecision { get; set; } = string.Empty;

    public decimal ServiceRadiusKm { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Draft;

    public decimal AverageRating { get; set; }

    public bool IsAvailable { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public DateTime? RateCardAcceptedAtUtc { get; set; }

    public IdentityDocumentType? IdentityDocumentType { get; set; }

    public string? IdentityDocumentNumber { get; set; }

    public string? IdentityDocumentFileName { get; set; }

    public string? IdentityDocumentContentType { get; set; }

    public string? IdentityDocumentStoredName { get; set; }

    public int ProfileVersion { get; set; }

    public DateTime? SubmittedAtUtc { get; set; }

    public bool IsResubmission { get; set; }

    public string? RejectionReason { get; set; }

    public ProviderProfileRevision? Revision { get; set; }

    public ICollection<ProviderVerificationEvent> VerificationHistory { get; set; } = new List<ProviderVerificationEvent>();

    public ICollection<ProviderCategory> CategoryExperiences { get; set; } = new List<ProviderCategory>();

    public ICollection<ProviderService> OfferedServices { get; set; } = new List<ProviderService>();

    public ICollection<ProviderWorkingHours> WorkingHours { get; set; } = new List<ProviderWorkingHours>();

    public ICollection<ProviderTimeOff> TimeOff { get; set; } = new List<ProviderTimeOff>();
}
