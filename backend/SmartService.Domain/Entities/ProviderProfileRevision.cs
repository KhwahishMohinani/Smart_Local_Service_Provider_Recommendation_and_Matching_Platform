using SmartService.Domain.Addresses;
using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

/// <summary>
/// Changes proposed for a verified provider. The live profile stays in use until an admin approves them.
/// </summary>
public sealed class ProviderProfileRevision : IPostalAddress
{
    public int Id { get; set; }

    public int ProviderId { get; set; }

    public VerificationStatus Status { get; set; } = VerificationStatus.Draft;

    public string? FullName { get; set; }

    public string BusinessName { get; set; } = string.Empty;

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

    public DateTime? RateCardAcceptedAtUtc { get; set; }

    public IdentityDocumentType? IdentityDocumentType { get; set; }

    public string? IdentityDocumentNumber { get; set; }

    public string? IdentityDocumentFileName { get; set; }

    public string? IdentityDocumentContentType { get; set; }

    public string? IdentityDocumentStoredName { get; set; }

    public ProviderProfile Provider { get; set; } = null!;

    public ICollection<ProviderRevisionCategory> Categories { get; set; } = new List<ProviderRevisionCategory>();

    public ICollection<ProviderRevisionService> Services { get; set; } = new List<ProviderRevisionService>();
}
