using SmartService.Application.Account.Dtos;

namespace SmartService.Application.Account;

public interface IAccountProfileStore
{
    /// <summary>Returns the profile of an active user, or null when no active user has this ID.</summary>
    Task<AccountProfileResponse?> FindAsync(string userId, CancellationToken cancellationToken);

    /// <summary>Updates the name of an active user, or returns null when no active user has this ID.</summary>
    Task<AccountProfileResponse?> UpdateFullNameAsync(string userId, string fullName, CancellationToken cancellationToken);
}
