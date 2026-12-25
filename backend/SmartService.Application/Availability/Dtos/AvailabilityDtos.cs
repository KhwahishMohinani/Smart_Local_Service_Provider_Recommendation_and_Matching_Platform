namespace SmartService.Application.Availability.Dtos;

public sealed record WorkingHoursRange(string DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);

public sealed record SaveWorkingHoursRequest(IReadOnlyList<WorkingHoursRange> WorkingHours);

public sealed record AddTimeOffRequest(DateTime StartsAt, DateTime EndsAt, string? Reason);

public sealed record TimeOffResponse(int Id, DateTime StartsAt, DateTime EndsAt, string Reason);

public sealed record ProviderAvailabilityResponse(
    IReadOnlyList<WorkingHoursRange> WorkingHours,
    IReadOnlyList<TimeOffResponse> TimeOff);
