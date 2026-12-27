using System.Globalization;
using SmartService.Application.Availability.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Domain.Entities;

namespace SmartService.Application.Availability;

public sealed class ProviderAvailabilityService : IProviderAvailabilityService
{
    private const int MaxRangesPerDay = 4;
    private const int MaxReasonLength = 200;

    private readonly IAvailabilityStore _availabilityStore;
    private readonly IPlatformClock _clock;

    public ProviderAvailabilityService(IAvailabilityStore availabilityStore, IPlatformClock clock)
    {
        _availabilityStore = availabilityStore;
        _clock = clock;
    }

    public async Task<ProviderAvailabilityResponse> GetOwnAvailabilityAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredProfileAsync(userId, cancellationToken);
        return ToResponse(profile);
    }

    public async Task<ProviderAvailabilityResponse> SaveOwnWorkingHoursAsync(
        string userId,
        SaveWorkingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var ranges = ParseWorkingHours(request);
        var profile = await GetRequiredProfileAsync(userId, cancellationToken);

        _availabilityStore.RemoveWorkingHours(profile.WorkingHours.ToArray());
        profile.WorkingHours.Clear();
        foreach (var range in ranges)
        {
            range.ProviderProfileId = profile.Id;
            profile.WorkingHours.Add(range);
        }

        await _availabilityStore.SaveChangesAsync(cancellationToken);
        return ToResponse(profile);
    }

    public async Task<ProviderAvailabilityResponse> AddOwnTimeOffAsync(
        string userId,
        AddTimeOffRequest request,
        CancellationToken cancellationToken)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (request.StartsAt.Kind != DateTimeKind.Unspecified || request.EndsAt.Kind != DateTimeKind.Unspecified)
        {
            throw new RequestValidationException("Enter time off in local time without a time zone.");
        }

        if (request.EndsAt <= request.StartsAt)
        {
            throw new RequestValidationException("Time off must end after it starts.");
        }

        if (request.EndsAt <= _clock.LocalNow)
        {
            throw new RequestValidationException("Time off must end in the future.");
        }

        if (reason.Length > MaxReasonLength)
        {
            throw new RequestValidationException("The time off reason is too long.");
        }

        var profile = await GetRequiredProfileAsync(userId, cancellationToken);
        var clashes = await _availabilityStore.FindActiveBookingSlotsAsync(
            profile.Id,
            request.StartsAt,
            request.EndsAt,
            cancellationToken);
        if (clashes.Count > 0)
        {
            var slots = string.Join(", ", clashes.Select(slot => slot.ToString("d MMM HH:mm", CultureInfo.InvariantCulture)));
            throw new RequestValidationException(
                $"You have {clashes.Count} job(s) during this time ({slots}). Cancel or reschedule them before adding time off.");
        }

        profile.TimeOff.Add(new ProviderTimeOff
        {
            ProviderProfileId = profile.Id,
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            Reason = reason
        });

        await _availabilityStore.SaveChangesAsync(cancellationToken);
        return ToResponse(profile);
    }

    public async Task<ProviderAvailabilityResponse> RemoveOwnTimeOffAsync(
        string userId,
        int timeOffId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredProfileAsync(userId, cancellationToken);
        var timeOff = profile.TimeOff.FirstOrDefault(block => block.Id == timeOffId)
            ?? throw new ResourceNotFoundException("The time off entry was not found.");

        _availabilityStore.RemoveTimeOff(timeOff);
        profile.TimeOff.Remove(timeOff);
        await _availabilityStore.SaveChangesAsync(cancellationToken);
        return ToResponse(profile);
    }

    private async Task<ProviderProfile> GetRequiredProfileAsync(string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ForbiddenAccessException("The current provider could not be identified.");
        }

        return await _availabilityStore.FindProfileWithAvailabilityAsync(userId, cancellationToken)
            ?? throw new ResourceNotFoundException("Save your business details before setting availability.");
    }

    private static List<ProviderWorkingHours> ParseWorkingHours(SaveWorkingHoursRequest request)
    {
        var ranges = new List<ProviderWorkingHours>();
        foreach (var range in request.WorkingHours ?? [])
        {
            if (!Enum.TryParse<DayOfWeek>(range.DayOfWeek, ignoreCase: true, out var day)
                || !Enum.IsDefined(day))
            {
                throw new RequestValidationException($"'{range.DayOfWeek}' is not a day of the week.");
            }

            if (!ProviderAvailabilityRules.IsValidRange(range.StartTime, range.EndTime))
            {
                throw new RequestValidationException($"Working hours on {day} must end after they start.");
            }

            ranges.Add(new ProviderWorkingHours
            {
                DayOfWeek = day,
                StartTime = range.StartTime,
                EndTime = range.EndTime
            });
        }

        if (ranges.GroupBy(range => range.DayOfWeek).Any(day => day.Count() > MaxRangesPerDay))
        {
            throw new RequestValidationException($"Add at most {MaxRangesPerDay} working ranges per day.");
        }

        if (ProviderAvailabilityRules.HasOverlappingRanges(ranges))
        {
            throw new RequestValidationException("Working hours on the same day cannot overlap.");
        }

        return ranges;
    }

    private ProviderAvailabilityResponse ToResponse(ProviderProfile profile)
    {
        var workingHours = profile.WorkingHours
            .OrderBy(range => DayOrder(range.DayOfWeek))
            .ThenBy(range => range.StartTime)
            .Select(range => new WorkingHoursRange(range.DayOfWeek.ToString(), range.StartTime, range.EndTime))
            .ToArray();

        var now = _clock.LocalNow;
        var timeOff = profile.TimeOff
            .Where(block => block.EndsAt > now)
            .OrderBy(block => block.StartsAt)
            .Select(block => new TimeOffResponse(block.Id, block.StartsAt, block.EndsAt, block.Reason))
            .ToArray();

        return new ProviderAvailabilityResponse(workingHours, timeOff);
    }

    private static int DayOrder(DayOfWeek day) => day == DayOfWeek.Sunday ? 7 : (int)day;
}
