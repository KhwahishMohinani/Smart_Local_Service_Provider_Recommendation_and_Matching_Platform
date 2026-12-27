using SmartService.Domain.Entities;

namespace SmartService.Application.Availability;

public static class ProviderAvailabilityRules
{
    private static readonly TimeSpan EndOfDay = TimeSpan.FromDays(1);

    public static TimeSpan EndOf(TimeOnly endTime) =>
        endTime == TimeOnly.MinValue ? EndOfDay : endTime.ToTimeSpan();

    public static bool IsValidRange(TimeOnly startTime, TimeOnly endTime) =>
        startTime.ToTimeSpan() < EndOf(endTime);

    /// <summary>
    /// Slots never cross midnight because they are one hour long and start on the hour.
    /// </summary>
    public static bool IsWithinWorkingHours(
        IEnumerable<ProviderWorkingHours> workingHours,
        DateTime slotStart,
        DateTime slotEnd)
    {
        var slotStartOfDay = slotStart.TimeOfDay;
        var slotEndOfDay = slotStartOfDay + (slotEnd - slotStart);

        return workingHours.Any(range =>
            range.DayOfWeek == slotStart.DayOfWeek
            && range.StartTime.ToTimeSpan() <= slotStartOfDay
            && slotEndOfDay <= EndOf(range.EndTime));
    }

    public static bool OverlapsTimeOff(
        IEnumerable<ProviderTimeOff> timeOff,
        DateTime slotStart,
        DateTime slotEnd)
    {
        return timeOff.Any(block => block.StartsAt < slotEnd && slotStart < block.EndsAt);
    }

    public static bool HasOverlappingRanges(IEnumerable<ProviderWorkingHours> workingHours)
    {
        return workingHours
            .GroupBy(range => range.DayOfWeek)
            .Any(day =>
            {
                var ordered = day.OrderBy(range => range.StartTime).ToArray();
                for (var index = 1; index < ordered.Length; index++)
                {
                    if (ordered[index].StartTime.ToTimeSpan() < EndOf(ordered[index - 1].EndTime))
                    {
                        return true;
                    }
                }

                return false;
            });
    }
}
