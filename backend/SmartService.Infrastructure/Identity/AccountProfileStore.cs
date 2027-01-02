using Microsoft.AspNetCore.Identity;
using SmartService.Application.Account;
using SmartService.Application.Account.Dtos;
using SmartService.Application.Addresses.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Addresses;
using SmartService.Domain.Identity;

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
        return user is null ? null : await MapAsync(user);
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
        await SaveUserAsync(user);
        return await MapAsync(user);
    }

    public async Task<AccountProfileResponse?> UpdateCustomerAddressAsync(
        string userId,
        PostalAddressResponse address,
        string displayAddress,
        CancellationToken cancellationToken)
    {
        var user = await FindActiveUserAsync(userId);
        if (user is null)
        {
            return null;
        }

        user.Country = string.IsNullOrWhiteSpace(address.Country) ? PostalAddress.DefaultCountry : address.Country;
        user.State = address.State;
        user.City = address.City;
        user.PinCode = address.PinCode;
        user.Area = address.Area;
        user.Road = address.Road;
        user.Building = address.Building;
        user.Landmark = address.Landmark;
        user.Address = displayAddress;
        await SaveUserAsync(user);
        return await MapAsync(user);
    }

    private async Task SaveUserAsync(ApplicationUser user)
    {
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                throw new ConcurrencyConflictException("Your profile was changed elsewhere. Reload and try again.");
            }

            throw new RequestValidationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }

    private async Task<ApplicationUser?> FindActiveUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user is { IsActive: true } ? user : null;
    }

    private async Task<AccountProfileResponse> MapAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var isCustomer = roles.Contains(UserRoleNames.Customer);

        return new AccountProfileResponse(
            user.FullName,
            user.Email ?? string.Empty,
            string.IsNullOrWhiteSpace(user.PhoneNumber) ? null : user.PhoneNumber,
            PostalAddress: isCustomer ? ToPostalAddress(user) : null,
            Address: isCustomer ? DisplayAddress(user) : null);
    }

    private static string DisplayAddress(ApplicationUser user)
    {
        return PostalAddress.HasStructuredFields(user) ? PostalAddress.Format(user) : user.Address;
    }

    private static PostalAddressResponse ToPostalAddress(ApplicationUser user) =>
        new(
            string.IsNullOrWhiteSpace(user.Country) ? PostalAddress.DefaultCountry : user.Country,
            user.State,
            user.City,
            user.PinCode,
            user.Area,
            user.Road,
            user.Building,
            user.Landmark);
}
