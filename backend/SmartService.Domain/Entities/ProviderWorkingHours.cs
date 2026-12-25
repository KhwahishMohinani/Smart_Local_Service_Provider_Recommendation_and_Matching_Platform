namespace SmartService.Domain.Entities;

public sealed class ProviderWorkingHours
{
    public int Id { get; set; }

    public int ProviderProfileId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    /// <summary>
    /// Midnight (00:00) means the range runs to the end of the day.
    /// </summary>
    public TimeOnly EndTime { get; set; }

    public ProviderProfile ProviderProfile { get; set; } = null!;
}
