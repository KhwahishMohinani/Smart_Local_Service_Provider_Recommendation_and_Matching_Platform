namespace SmartService.Application.Common.Time;

public sealed class PlatformClock : IPlatformClock
{
    public const string DefaultTimeZoneId = "Asia/Kolkata";

    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public PlatformClock(TimeProvider timeProvider, TimeZoneInfo timeZone)
    {
        _timeProvider = timeProvider;
        _timeZone = timeZone;
    }

    public DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    public DateTime LocalNow => ToLocal(UtcNow);

    public DateTime ToUtc(DateTime platformLocal)
    {
        var unspecified = DateTime.SpecifyKind(platformLocal, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, _timeZone);
    }

    public DateTime ToLocal(DateTime utc)
    {
        var asUtc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(asUtc, _timeZone), DateTimeKind.Unspecified);
    }
}
