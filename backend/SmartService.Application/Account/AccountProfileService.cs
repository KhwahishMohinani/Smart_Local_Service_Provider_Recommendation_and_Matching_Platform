using SmartService.Application.Account.Dtos;
using SmartService.Application.Auth;
using SmartService.Application.Auth.Exceptions;

namespace SmartService.Application.Account;

public sealed class AccountProfileService : IAccountProfileService
{
    private readonly IAccountProfileStore _store;

    public AccountProfileService(IAccountProfileStore store)
    {
        _store = store;
    }

    public async Task<AccountProfileResponse> GetOwnProfileAsync(string userId, CancellationToken cancellationToken)
    {
        EnsureIdentified(userId);
        return await _store.FindAsync(userId, cancellationToken) ?? throw UnidentifiedUser();
    }

    public async Task<AccountProfileResponse> UpdateOwnProfileAsync(
        string userId,
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken)
    {
        EnsureIdentified(userId);
        var fullName = FullNameRules.Normalize(request.FullName);
        return await _store.UpdateFullNameAsync(userId, fullName, cancellationToken) ?? throw UnidentifiedUser();
    }

    private static void EnsureIdentified(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw UnidentifiedUser();
        }
    }

    private static AuthenticationFailedException UnidentifiedUser() =>
        new("The current user could not be identified.");
}
