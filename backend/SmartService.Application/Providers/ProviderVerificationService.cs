using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

public sealed class ProviderVerificationService : IProviderVerificationService
{
    private readonly IProviderProfileStore _providerProfileStore;
    private readonly IIdentityDocumentStore _identityDocumentStore;

    public ProviderVerificationService(
        IProviderProfileStore providerProfileStore,
        IIdentityDocumentStore identityDocumentStore)
    {
        _providerProfileStore = providerProfileStore;
        _identityDocumentStore = identityDocumentStore;
    }

    public async Task<IReadOnlyList<AdminProviderSummaryResponse>> ListProvidersAsync(
        string? verificationStatus,
        CancellationToken cancellationToken)
    {
        var parsedStatus = ParseOptionalStatus(verificationStatus);
        var profiles = await _providerProfileStore.ListAsync(parsedStatus, cancellationToken);
        return profiles.Select(ProviderProfileMapper.ToSummary).ToArray();
    }

    public async Task<ProviderProfileResponse> GetProviderAsync(
        int providerId,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileStore.FindByIdAsync(providerId, cancellationToken)
            ?? throw new ResourceNotFoundException("The provider profile was not found.");

        return ProviderProfileMapper.ToResponse(profile);
    }

    public async Task<IdentityDocumentFile> GetProviderIdentityDocumentAsync(
        int providerId,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileStore.FindByIdAsync(providerId, cancellationToken)
            ?? throw new ResourceNotFoundException("The provider profile was not found.");

        if (string.IsNullOrWhiteSpace(profile.IdentityDocumentStoredName)
            || string.IsNullOrWhiteSpace(profile.IdentityDocumentFileName)
            || string.IsNullOrWhiteSpace(profile.IdentityDocumentContentType))
        {
            throw new ResourceNotFoundException("The identity document was not found.");
        }

        var content = await _identityDocumentStore.OpenReadAsync(
            profile.Id,
            profile.IdentityDocumentStoredName,
            cancellationToken);

        return new IdentityDocumentFile(
            content,
            profile.IdentityDocumentContentType,
            profile.IdentityDocumentFileName);
    }

    public async Task<ProviderProfileResponse> UpdateVerificationAsync(
        int providerId,
        UpdateProviderVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var nextStatus = ParseRequiredAdminStatus(request.Status);
        var profile = await _providerProfileStore.FindByIdAsync(providerId, cancellationToken)
            ?? throw new ResourceNotFoundException("The provider profile was not found.");

        EnsureAdminTransitionIsAllowed(profile.VerificationStatus, nextStatus);

        profile.VerificationStatus = nextStatus;
        profile.IsActive = nextStatus != VerificationStatus.Suspended;
        await _providerProfileStore.SaveChangesAsync(cancellationToken);
        return ProviderProfileMapper.ToResponse(profile);
    }

    private static VerificationStatus? ParseOptionalStatus(string? verificationStatus)
    {
        if (string.IsNullOrWhiteSpace(verificationStatus))
        {
            return null;
        }

        if (verificationStatus.Equals("Pending", StringComparison.OrdinalIgnoreCase))
        {
            return VerificationStatus.PendingVerification;
        }

        if (!Enum.TryParse<VerificationStatus>(verificationStatus, ignoreCase: true, out var parsedStatus))
        {
            throw new RequestValidationException("Verification status is not valid.");
        }

        return parsedStatus;
    }

    private static VerificationStatus ParseRequiredAdminStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)
            || !Enum.TryParse<VerificationStatus>(status, ignoreCase: true, out var parsedStatus)
            || parsedStatus == VerificationStatus.PendingVerification)
        {
            throw new RequestValidationException("Admin verification status must be Verified, Rejected, or Suspended.");
        }

        return parsedStatus;
    }

    private static void EnsureAdminTransitionIsAllowed(
        VerificationStatus currentStatus,
        VerificationStatus nextStatus)
    {
        if (nextStatus is VerificationStatus.Verified or VerificationStatus.Rejected)
        {
            if (currentStatus != VerificationStatus.PendingVerification)
            {
                throw new RequestValidationException(
                    "Only providers pending verification can be approved or rejected.");
            }

            return;
        }

        if (currentStatus is VerificationStatus.PendingVerification
            or VerificationStatus.Verified
            or VerificationStatus.Rejected)
        {
            return;
        }

        throw new RequestValidationException(
            "Only pending, verified, or rejected providers can be suspended.");
    }
}
