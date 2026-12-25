namespace SmartService.Application.Matching;

public static class MatchingTimeRules
{
    public static readonly TimeSpan SlotLength = TimeSpan.FromHours(1);

    public static readonly TimeSpan OfferWindow = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan ConfirmationCutoff = TimeSpan.FromHours(2);

    /// <summary>
    /// Cutoff plus one full offer window, so the first provider is never given less than 15 minutes.
    /// </summary>
    public static readonly TimeSpan MinimumLeadTime = ConfirmationCutoff + OfferWindow;

    /// <summary>
    /// The latest preferred date is today plus this many days, inclusive.
    /// </summary>
    public const int MaxBookingDaysAhead = 4;

    public static DateTime MatchingDeadlineUtc(DateTime slotStartUtc) => slotStartUtc - ConfirmationCutoff;

    public static DateTime OfferExpiryUtc(DateTime nowUtc, DateTime matchingDeadlineUtc)
    {
        var fullWindow = nowUtc + OfferWindow;
        return fullWindow < matchingDeadlineUtc ? fullWindow : matchingDeadlineUtc;
    }

    public static bool CanStillOffer(DateTime nowUtc, DateTime matchingDeadlineUtc) => nowUtc < matchingDeadlineUtc;

    public static bool IsWholeHour(TimeOnly time) => time is { Minute: 0, Second: 0, Millisecond: 0 };

    public static bool HasMinimumLeadTime(DateTime nowUtc, DateTime slotStartUtc) =>
        slotStartUtc - nowUtc >= MinimumLeadTime;
}
