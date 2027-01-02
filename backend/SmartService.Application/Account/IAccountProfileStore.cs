using SmartService.Application.Account.Dtos;
using SmartService.Application.Addresses.Dtos;

namespace SmartService.Application.Account;

public interface IAccountProfileStore
{
    /// <summary>Returns the profile of an active user, or null when no active user has this ID.</summary>
    Task<AccountProfileResponse?> FindAsync(string userId, CancellationToken cancellationToken);

    /// <summary>Updates the name of an active user, or returns null when no active user has this ID.</summary>
    Task<AccountProfileResponse?> UpdateFullNameAsync(string userId, string fullName, CancellationToken cancellationToken);

    /// <summary>Updates the saved address of an active customer, or returns null when no active user has this ID.</summary>
    Task<AccountProfileResponse?> UpdateCustomerAddressAsync(
        string userId,
        PostalAddressResponse address,
        string displayAddress,
        CancellationToken cancellationToken);
}
