using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

public sealed class ProviderVerificationService : IProviderVerificationService
{
    private static readonly VerificationStatus[] AdminSettableStatuses =
    [
        VerificationStatus.Verified,
        VerificationStatus.Rejected,
        VerificationStatus.Suspended
    ];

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

        return await _identityDocumentStore.OpenProfileDocumentAsync(profile, cancellationToken);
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

        return FindStatusByName(Enum.GetValues<VerificationStatus>(), verificationStatus)
            ?? throw new RequestValidationException("Verification status is not valid.");
    }

    private static VerificationStatus ParseRequiredAdminStatus(string? status)
    {
        return FindStatusByName(AdminSettableStatuses, status)
            ?? throw new RequestValidationException("Admin verification status must be Verified, Rejected, or Suspended.");
    }

    private static VerificationStatus? FindStatusByName(
        IEnumerable<VerificationStatus> allowedStatuses,
        string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var trimmedName = name.Trim();
        return allowedStatuses
            .Cast<VerificationStatus?>()
            .FirstOrDefault(status => status.ToString()!.Equals(trimmedName, StringComparison.OrdinalIgnoreCase));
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
