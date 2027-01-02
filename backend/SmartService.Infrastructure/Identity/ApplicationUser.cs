using Microsoft.AspNetCore.Identity;
using SmartService.Domain.Addresses;

namespace SmartService.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser, IPostalAddress
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string Country { get; set; } = PostalAddress.DefaultCountry;

    public string State { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string PinCode { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;

    public string Road { get; set; } = string.Empty;

    public string Building { get; set; } = string.Empty;

    public string Landmark { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;
}
