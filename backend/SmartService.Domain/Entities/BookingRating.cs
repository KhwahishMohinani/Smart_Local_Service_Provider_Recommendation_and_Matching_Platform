namespace SmartService.Domain.Entities;

public sealed class BookingRating
{
    public const int MinStars = 1;
    public const int MaxStars = 5;
    public const int CommentMaxLength = 500;

    public int Id { get; set; }

    public int BookingId { get; set; }

    public string CustomerUserId { get; set; } = string.Empty;

    public int ProviderProfileId { get; set; }

    public int Stars { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public Booking Booking { get; set; } = null!;

    public ProviderProfile ProviderProfile { get; set; } = null!;
}
