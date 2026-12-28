using Microsoft.AspNetCore.Identity;
using SmartService.Application.Account;
using SmartService.Application.Account.Dtos;
using SmartService.Application.Common.Exceptions;

namespace SmartService.Infrastructure.Identity;

public sealed class AccountProfileStore : IAccountProfileStore
{
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountProfileStore(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<AccountProfileResponse?> FindAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await FindActiveUserAsync(userId);
        return user is null ? null : Map(user);
    }

    public async Task<AccountProfileResponse?> UpdateFullNameAsync(
        string userId,
        string fullName,
        CancellationToken cancellationToken)
    {
        var user = await FindActiveUserAsync(userId);
        if (user is null)
        {
            return null;
        }

        user.FullName = fullName;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                throw new ConcurrencyConflictException("Your profile was changed elsewhere. Reload and try again.");
            }

            throw new RequestValidationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }

        return Map(user);
    }

    private async Task<ApplicationUser?> FindActiveUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user is { IsActive: true } ? user : null;
    }

    private static AccountProfileResponse Map(ApplicationUser user) =>
        new(
            user.FullName,
            user.Email ?? string.Empty,
            string.IsNullOrWhiteSpace(user.PhoneNumber) ? null : user.PhoneNumber);
}
