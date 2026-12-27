using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

internal static class ProviderVerificationRules
{
    public static void EnsureIdentityProofIsComplete(ProviderProfile profile)
    {
        var hasIdentityProof = profile.IdentityDocumentType is not null
            && !string.IsNullOrWhiteSpace(profile.IdentityDocumentNumber)
            && !string.IsNullOrWhiteSpace(profile.IdentityDocumentStoredName);

        if (!hasIdentityProof)
        {
            throw new RequestValidationException("Add identity proof before continuing.");
        }
    }

    public static void EnsureSubmissionRequirements(ProviderProfile profile)
    {
        EnsureIdentityProofIsComplete(profile);

        if (!profile.OfferedServices.Any(offeredService => offeredService.IsActive))
        {
            throw new RequestValidationException("Add at least one service before submitting for verification.");
        }

        var rateCardAcceptedAtUtc = profile.Revision is { } revision
            ? revision.RateCardAcceptedAtUtc
            : profile.RateCardAcceptedAtUtc;
        if (rateCardAcceptedAtUtc is null)
        {
            throw new RequestValidationException("Accept the rate card before submitting for verification.");
        }
    }

    public static void RecordEvent(
        ProviderProfile profile,
        ProviderVerificationAction action,
        string actorUserId,
        string actorName,
        string? reason = null)
    {
        profile.VerificationHistory.Add(new ProviderVerificationEvent
        {
            ProviderId = profile.Id,
            Action = action,
            IsRevision = profile.Revision is not null && action != ProviderVerificationAction.Suspended,
            Reason = reason,
            ActorUserId = actorUserId,
            ActorName = actorName,
            OccurredAtUtc = DateTime.UtcNow
        });
    }
}
