using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

public sealed class BookingStatusChange
{
    public int Id { get; set; }

    public int BookingId { get; set; }

    public BookingStatus? FromStatus { get; set; }

    public BookingStatus ToStatus { get; set; }

    public string ChangedByUserId { get; set; } = string.Empty;

    public DateTime ChangedAtUtc { get; set; }

    public Booking Booking { get; set; } = null!;
}
