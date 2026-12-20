using Microsoft.Extensions.Hosting;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;

namespace SmartService.Infrastructure.Identity;

public sealed class IdentityDocumentStore : IIdentityDocumentStore
{
    private readonly string _rootPath;

    public IdentityDocumentStore(IHostEnvironment environment)
    {
        _rootPath = Path.Combine(environment.ContentRootPath, "App_Data", "identity-documents");
    }

    public async Task<string> SaveAsync(
        int providerId,
        string originalFileName,
        Stream content,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var directory = GetProviderDirectory(providerId);
        Directory.CreateDirectory(directory);

        var path = Path.Combine(directory, storedFileName);
        await using var fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fileStream, cancellationToken);
        return storedFileName;
    }

    public Task<Stream> OpenReadAsync(
        int providerId,
        string storedFileName,
        CancellationToken cancellationToken)
    {
        var path = GetStoredFilePath(providerId, storedFileName);
        if (!File.Exists(path))
        {
            throw new ResourceNotFoundException("The identity document was not found.");
        }

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(
        int providerId,
        string storedFileName,
        CancellationToken cancellationToken)
    {
        var path = GetStoredFilePath(providerId, storedFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string GetProviderDirectory(int providerId)
    {
        return Path.Combine(_rootPath, providerId.ToString());
    }

    private string GetStoredFilePath(int providerId, string storedFileName)
    {
        var safeFileName = Path.GetFileName(storedFileName);
        if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName != storedFileName)
        {
            throw new ResourceNotFoundException("The identity document was not found.");
        }

        return Path.Combine(GetProviderDirectory(providerId), safeFileName);
    }
}
