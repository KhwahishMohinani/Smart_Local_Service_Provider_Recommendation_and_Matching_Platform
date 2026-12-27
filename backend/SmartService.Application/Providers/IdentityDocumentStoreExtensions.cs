using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Entities;

namespace SmartService.Application.Providers;

internal static class IdentityDocumentStoreExtensions
{
    public static async Task<IdentityDocumentFile> OpenProfileDocumentAsync(
        this IIdentityDocumentStore identityDocumentStore,
        ProviderProfile profile,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(profile.IdentityDocumentStoredName)
            || string.IsNullOrWhiteSpace(profile.IdentityDocumentFileName)
            || string.IsNullOrWhiteSpace(profile.IdentityDocumentContentType))
        {
            throw new ResourceNotFoundException("The identity document was not found.");
        }

        var content = await identityDocumentStore.OpenReadAsync(
            profile.Id,
            profile.IdentityDocumentStoredName,
            cancellationToken);

        return new IdentityDocumentFile(
            content,
            profile.IdentityDocumentContentType,
            profile.IdentityDocumentFileName);
    }
}
