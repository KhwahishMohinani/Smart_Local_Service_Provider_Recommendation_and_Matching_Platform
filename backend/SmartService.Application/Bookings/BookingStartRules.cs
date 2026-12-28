using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

/// <summary>
/// The provider starts a job by entering a customer-held code. The code is issued only
/// near the booked slot so it cannot be shared days in advance.
/// Slot times are platform-local, matching <see cref="SmartService.Domain.Entities.Booking.SlotStart"/>.
/// </summary>
public static class BookingStartRules
{
    public static readonly TimeSpan EarlyArrival = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan LateGrace = TimeSpan.FromMinutes(30);

    public const int OtpLength = 4;

    public const int MaxFailedAttempts = 5;

    public static DateTime WindowOpensAt(DateTime slotStart) => slotStart - EarlyArrival;

    public static DateTime WindowClosesAt(DateTime slotEnd) => slotEnd + LateGrace;

    public static bool IsWindowOpen(DateTime localNow, DateTime slotStart, DateTime slotEnd) =>
        localNow >= WindowOpensAt(slotStart) && localNow <= WindowClosesAt(slotEnd);

    public static bool HasWindowClosed(DateTime localNow, DateTime slotEnd) =>
        localNow > WindowClosesAt(slotEnd);

    /// <summary>
    /// True when the system cancelled the booking because nobody started it in time.
    /// An expression so other rules can reuse it in database queries.
    /// </summary>
    public static Expression<Func<Booking, bool>> IsMissedStart { get; } = booking =>
        booking.Status == BookingStatus.Cancelled
        && booking.StatusChanges.Any(change =>
            change.FromStatus == BookingStatus.Accepted
            && change.ToStatus == BookingStatus.Cancelled
            && change.ChangedByUserId == BookingActors.SystemUserId);

    private static readonly Func<Booking, bool> IsMissedStartCompiled = IsMissedStart.Compile();

    /// <summary>
    /// Needs <see cref="Booking.StatusChanges"/> to be loaded.
    /// </summary>
    public static bool WasMissedStart(Booking booking) => IsMissedStartCompiled(booking);

    public static string GenerateOtp() =>
        RandomNumberGenerator.GetInt32(0, 10_000).ToString($"D{OtpLength}");

    public static bool IsWellFormedOtp(string? otp) =>
        otp is { Length: OtpLength } && otp.All(char.IsAsciiDigit);

    public static bool OtpMatches(string expected, string actual)
    {
        if (expected.Length != actual.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(actual));
    }
}
