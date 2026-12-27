namespace SmartService.Domain.Entities;

public sealed class ProviderTimeOff
{
    public int Id { get; set; }

    public int ProviderProfileId { get; set; }

    /// <summary>
    /// Platform-local time.
    /// </summary>
    public DateTime StartsAt { get; set; }

    /// <summary>
    /// Platform-local time.
    /// </summary>
    public DateTime EndsAt { get; set; }

    public string Reason { get; set; } = string.Empty;

    public ProviderProfile ProviderProfile { get; set; } = null!;
}
