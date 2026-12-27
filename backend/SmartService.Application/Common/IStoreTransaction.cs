namespace SmartService.Application.Common;

/// <summary>
/// Disposing without committing rolls the transaction back.
/// </summary>
public interface IStoreTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
