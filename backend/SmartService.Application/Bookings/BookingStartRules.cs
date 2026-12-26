using System.Security.Cryptography;
using System.Text;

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
