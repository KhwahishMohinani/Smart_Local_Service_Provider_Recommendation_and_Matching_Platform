using SmartService.Application.Matching;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Availability;

public sealed class ProviderAvailabilityChecker : IProviderAvailabilityChecker
{
    private readonly IAvailabilityStore _availabilityStore;

    public ProviderAvailabilityChecker(IAvailabilityStore availabilityStore)
    {
        _availabilityStore = availabilityStore;
    }

    public async Task<bool> IsFreeAsync(
        ProviderProfile provider,
        DateTime slotStart,
        CancellationToken cancellationToken)
    {
        if (provider.VerificationStatus != VerificationStatus.Verified || !provider.IsActive || !provider.IsAvailable)
        {
            return false;
        }

        var slotEnd = slotStart + MatchingTimeRules.SlotLength;
        if (!ProviderAvailabilityRules.IsWithinWorkingHours(provider.WorkingHours, slotStart, slotEnd)
            || ProviderAvailabilityRules.OverlapsTimeOff(provider.TimeOff, slotStart, slotEnd))
        {
            return false;
        }

        return !await _availabilityStore.HasActiveBookingAsync(provider.Id, slotStart, cancellationToken);
    }
}
