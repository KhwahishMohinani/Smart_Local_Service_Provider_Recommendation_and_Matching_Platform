using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

public sealed class Booking
{
    public int Id { get; set; }

    public int ServiceRequestId { get; set; }

    public string CustomerUserId { get; set; } = string.Empty;

    public int ProviderProfileId { get; set; }

    public int ServiceId { get; set; }

    /// <summary>
    /// Platform-local start of the one-hour slot, always on the hour.
    /// </summary>
    public DateTime SlotStart { get; set; }

    public DateTime SlotEnd { get; set; }

    public decimal Price { get; set; }

    public int MatchScore { get; set; }

    public string MatchReasons { get; set; } = string.Empty;

    public BookingStatus Status { get; set; } = BookingStatus.Accepted;

    /// <summary>
    /// Four-digit code shown only to the customer during the start window.
    /// Cleared when the job starts or the booking is cancelled.
    /// </summary>
    public string? StartOtp { get; set; }

    public int StartOtpFailedAttempts { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    /// <summary>
    /// Set when the job is marked completed. Payment is collected offline and recorded separately.
    /// </summary>
    public BookingPaymentStatus? PaymentStatus { get; set; }

    public DateTime? PaidAtUtc { get; set; }

    /// <summary>
    /// The provider or admin who recorded the offline payment.
    /// </summary>
    public string? PaidByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public ServiceRequest ServiceRequest { get; set; } = null!;

    public ProviderProfile ProviderProfile { get; set; } = null!;

    public Service Service { get; set; } = null!;

    public ICollection<BookingStatusChange> StatusChanges { get; set; } = new List<BookingStatusChange>();

    public BookingRating? Rating { get; set; }
}
