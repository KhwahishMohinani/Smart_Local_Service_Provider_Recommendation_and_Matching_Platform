namespace SmartService.Application.Common.Time;

/// <summary>
/// Customer slots, working hours and time off are entered in the platform's time zone,
/// while deadlines are stored in UTC. Every conversion goes through this clock.
/// </summary>
public interface IPlatformClock
{
    DateTime UtcNow { get; }

    DateTime LocalNow { get; }

    DateTime ToUtc(DateTime platformLocal);

    DateTime ToLocal(DateTime utc);
}
