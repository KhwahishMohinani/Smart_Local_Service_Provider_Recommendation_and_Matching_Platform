namespace SmartService.Application.Bookings.Dtos;

public sealed record BookingStatusChangeResponse(
    string? FromStatus,
    string ToStatus,
    string ChangedBy,
    DateTime ChangedAtUtc);

public sealed record BookingResponse(
    int Id,
    int ServiceRequestId,
    string ServiceName,
    string CategoryName,
    string Description,
    string Address,
    DateTime SlotStart,
    DateTime SlotEnd,
    decimal Price,
    decimal? PartnerTakeHome,
    string Status,
    int ProviderProfileId,
    string ProviderBusinessName,
    string CustomerName,
    int MatchScore,
    IReadOnlyList<string> MatchReasons,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime StartWindowOpensAt,
    DateTime StartWindowClosesAt,
    bool IsStartWindowOpen,
    bool HasStartWindowClosed,
    bool IsStartOtpLocked,
    string? StartOtp,
    DateTime? StartedAtUtc,
    string? PaymentStatus,
    DateTime? PaidAtUtc,
    int? CustomerRatingStars,
    string? CustomerRatingComment,
    bool CanRate,
    IReadOnlyList<BookingStatusChangeResponse> History);

public sealed record UpdateBookingStatusRequest(string Status);

public sealed record StartBookingRequest(string Otp);

public sealed record RateBookingRequest(int Stars, string? Comment);
