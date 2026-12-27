using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

public sealed class ServiceRequest
{
    public int Id { get; set; }

    public string CustomerUserId { get; set; } = string.Empty;

    public int ServiceId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public DateOnly PreferredDate { get; set; }

    public TimeOnly PreferredTime { get; set; }

    public ServiceRequestStatus Status { get; set; } = ServiceRequestStatus.Matching;

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Incremented each time matching restarts, so candidates and offers from an earlier
    /// ranking are never reused after the customer edits the request.
    /// </summary>
    public int MatchingRound { get; set; }

    /// <summary>
    /// Latest moment a provider can still accept: two hours before the slot starts.
    /// </summary>
    public DateTime? MatchingDeadlineUtc { get; set; }

    /// <summary>
    /// Changes on every write, so a stale copy of the request cannot overwrite a newer one.
    /// </summary>
    public byte[] RowVersion { get; set; } = [];

    public Service Service { get; set; } = null!;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
