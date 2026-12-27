using SmartService.Application.Account;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Entities;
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
    private readonly IAccountProfileStore _accountProfileStore;
    private readonly ProviderRevisionEditor _revisionEditor;

    public ProviderVerificationService(
        IProviderProfileStore providerProfileStore,
        IIdentityDocumentStore identityDocumentStore,
        IAccountProfileStore accountProfileStore)
    {
        _providerProfileStore = providerProfileStore;
        _identityDocumentStore = identityDocumentStore;
        _accountProfileStore = accountProfileStore;
        _revisionEditor = new ProviderRevisionEditor(providerProfileStore);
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
        var profile = await GetRequiredProviderAsync(providerId, cancellationToken);
        return await ToAdminResponseAsync(profile, cancellationToken);
    }

    public async Task<IdentityDocumentFile> GetProviderIdentityDocumentAsync(
        int providerId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredProviderAsync(providerId, cancellationToken);
        return await _identityDocumentStore.OpenProfileDocumentAsync(profile, cancellationToken);
    }

    public async Task<IdentityDocumentFile> GetProviderRevisionDocumentAsync(
        int providerId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredProviderAsync(providerId, cancellationToken);
        if (!ProviderRevisionRules.HasPendingRevision(profile))
        {
            throw new ResourceNotFoundException("The identity document was not found.");
        }

        return await _identityDocumentStore.OpenRevisionDocumentAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> UpdateVerificationAsync(
        int providerId,
        string adminUserId,
        UpdateProviderVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var nextStatus = ParseRequiredAdminStatus(request.Status);
        var profile = await GetRequiredProviderAsync(providerId, cancellationToken);
        EnsureProfileIsCurrent(profile, request.ProfileVersion);
        EnsureAdminTransitionIsAllowed(profile, nextStatus);
        var reason = NormalizeReason(nextStatus, request.Reason);

        if (nextStatus == VerificationStatus.Verified)
        {
            ProviderVerificationRules.EnsureSubmissionRequirements(profile);
        }

        var admin = await _accountProfileStore.FindAsync(adminUserId, cancellationToken);
        ProviderVerificationRules.RecordEvent(
            profile,
            ToAction(nextStatus),
            adminUserId,
            admin?.FullName ?? "Admin",
            reason);

        string? obsoleteDocument;
        await using (var transaction = await _providerProfileStore.BeginTransactionAsync(cancellationToken))
        {
            obsoleteDocument = await ApplyDecisionAsync(profile, nextStatus, reason, cancellationToken);
            profile.ProfileVersion++;
            await _providerProfileStore.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await _identityDocumentStore.DeleteIfPresentAsync(profile.Id, obsoleteDocument, cancellationToken);
        return await ToAdminResponseAsync(profile, cancellationToken);
    }

    private async Task<ProviderProfile> GetRequiredProviderAsync(int providerId, CancellationToken cancellationToken)
    {
        return await _providerProfileStore.FindByIdAsync(providerId, cancellationToken)
            ?? throw new ResourceNotFoundException("The provider profile was not found.");
    }

    private async Task<ProviderProfileResponse> ToAdminResponseAsync(
        ProviderProfile profile,
        CancellationToken cancellationToken)
    {
        var account = await _accountProfileStore.FindAsync(profile.UserId, cancellationToken);
        var history = await _providerProfileStore.ListVerificationHistoryAsync(profile.Id, cancellationToken);
        return ProviderProfileMapper.ToAdminResponse(profile, account, history);
    }

    /// <summary>Applies the decision and returns the identity file that is no longer needed.</summary>
    private async Task<string?> ApplyDecisionAsync(
        ProviderProfile profile,
        VerificationStatus nextStatus,
        string? reason,
        CancellationToken cancellationToken)
    {
        profile.RejectionReason = nextStatus == VerificationStatus.Rejected ? reason : null;

        if (profile.Revision is not { } revision)
        {
            profile.VerificationStatus = nextStatus;
            profile.IsActive = nextStatus != VerificationStatus.Suspended;
            return null;
        }

        if (nextStatus == VerificationStatus.Verified)
        {
            return await ApproveRevisionAsync(profile, revision, cancellationToken);
        }

        var revisionDocument = ProviderRevisionRules.RevisionOnlyDocument(profile);
        _providerProfileStore.RemoveRevision(revision);
        if (nextStatus == VerificationStatus.Suspended)
        {
            profile.VerificationStatus = VerificationStatus.Suspended;
            profile.IsActive = false;
        }

        return revisionDocument;
    }

    private async Task<string?> ApproveRevisionAsync(
        ProviderProfile profile,
        ProviderProfileRevision revision,
        CancellationToken cancellationToken)
    {
        var previousDocument = ProviderRevisionRules.HasNewIdentityDocument(profile, revision)
            ? profile.IdentityDocumentStoredName
            : null;

        if (revision.FullName is not null)
        {
            _ = await _accountProfileStore.UpdateFullNameAsync(profile.UserId, revision.FullName, cancellationToken)
                ?? throw new ResourceNotFoundException("The provider account was not found.");
        }

        await _revisionEditor.ApplyAsync(profile, cancellationToken);
        return previousDocument;
    }

    private static void EnsureProfileIsCurrent(ProviderProfile profile, int? profileVersion)
    {
        if (profileVersion is null)
        {
            throw new RequestValidationException("The profile version is required.");
        }

        if (profileVersion != profile.ProfileVersion)
        {
            throw new ConcurrencyConflictException(
                "This provider profile changed while you were reviewing it. Review the latest details and try again.");
        }
    }

    private static string? NormalizeReason(VerificationStatus nextStatus, string? reason)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return nextStatus == VerificationStatus.Rejected
                ? throw new RequestValidationException("Enter a reason for rejecting this provider.")
                : null;
        }

        if (trimmed.Length > ProviderVerificationEvent.ReasonMaxLength)
        {
            throw new RequestValidationException(
                $"The reason must be {ProviderVerificationEvent.ReasonMaxLength} characters or fewer.");
        }

        return trimmed;
    }

    private static ProviderVerificationAction ToAction(VerificationStatus status) => status switch
    {
        VerificationStatus.Verified => ProviderVerificationAction.Approved,
        VerificationStatus.Rejected => ProviderVerificationAction.Rejected,
        _ => ProviderVerificationAction.Suspended
    };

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

    private static void EnsureAdminTransitionIsAllowed(ProviderProfile profile, VerificationStatus nextStatus)
    {
        if (nextStatus is VerificationStatus.Verified or VerificationStatus.Rejected)
        {
            if (!ProviderRevisionRules.IsAwaitingReview(profile))
            {
                throw new RequestValidationException(
                    "Only providers pending verification can be approved or rejected.");
            }

            return;
        }

        if (profile.VerificationStatus is VerificationStatus.PendingVerification
            or VerificationStatus.Verified
            or VerificationStatus.Rejected)
        {
            return;
        }

        throw new RequestValidationException(
            "Only pending, verified, or rejected providers can be suspended.");
    }
}
