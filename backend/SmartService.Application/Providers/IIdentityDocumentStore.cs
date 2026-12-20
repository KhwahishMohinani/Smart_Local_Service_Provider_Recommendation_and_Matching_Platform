namespace SmartService.Application.Providers;

public interface IIdentityDocumentStore
{
    Task<string> SaveAsync(
        int providerId,
        string originalFileName,
        Stream content,
        CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(
        int providerId,
        string storedFileName,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        int providerId,
        string storedFileName,
        CancellationToken cancellationToken);
}
