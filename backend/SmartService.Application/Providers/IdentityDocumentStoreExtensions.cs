using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Entities;

namespace SmartService.Application.Providers;

internal static class IdentityDocumentStoreExtensions
{
    public static Task<IdentityDocumentFile> OpenProfileDocumentAsync(
        this IIdentityDocumentStore identityDocumentStore,
        ProviderProfile profile,
        CancellationToken cancellationToken)
    {
        return identityDocumentStore.OpenDocumentAsync(
            profile.Id,
            profile.IdentityDocumentStoredName,
            profile.IdentityDocumentFileName,
            profile.IdentityDocumentContentType,
            cancellationToken);
    }

    public static Task<IdentityDocumentFile> OpenRevisionDocumentAsync(
        this IIdentityDocumentStore identityDocumentStore,
        ProviderProfile profile,
        CancellationToken cancellationToken)
    {
        var revision = profile.Revision
            ?? throw new ResourceNotFoundException("The identity document was not found.");

        return identityDocumentStore.OpenDocumentAsync(
            profile.Id,
            revision.IdentityDocumentStoredName,
            revision.IdentityDocumentFileName,
            revision.IdentityDocumentContentType,
            cancellationToken);
    }

    public static async Task DeleteIfPresentAsync(
        this IIdentityDocumentStore identityDocumentStore,
        int providerId,
        string? storedName,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(storedName))
        {
            await identityDocumentStore.DeleteAsync(providerId, storedName, cancellationToken);
        }
    }

    private static async Task<IdentityDocumentFile> OpenDocumentAsync(
        this IIdentityDocumentStore identityDocumentStore,
        int providerId,
        string? storedName,
        string? fileName,
        string? contentType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(storedName)
            || string.IsNullOrWhiteSpace(fileName)
            || string.IsNullOrWhiteSpace(contentType))
        {
            throw new ResourceNotFoundException("The identity document was not found.");
        }

        var content = await identityDocumentStore.OpenReadAsync(providerId, storedName, cancellationToken);
        return new IdentityDocumentFile(content, contentType, fileName);
    }
}
