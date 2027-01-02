using SmartService.Application.Account.Dtos;
using SmartService.Application.Addresses;
using SmartService.Application.Auth;
using SmartService.Application.Auth.Exceptions;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;
using SmartService.Domain.Identity;

namespace SmartService.Application.Account;

public sealed class AccountProfileService : IAccountProfileService
{
    private readonly IAccountProfileStore _store;
    private readonly IProviderProfileService _providerProfileService;
    private readonly IIdentityAccountService _identityAccountService;

    public AccountProfileService(
        IAccountProfileStore store,
        IProviderProfileService providerProfileService,
        IIdentityAccountService identityAccountService)
    {
        _store = store;
        _providerProfileService = providerProfileService;
        _identityAccountService = identityAccountService;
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
        var addressValues = await NormalizeCustomerAddressAsync(userId, request, cancellationToken);
        var current = await _store.FindAsync(userId, cancellationToken) ?? throw UnidentifiedUser();
        var pendingNameReview = await _providerProfileService.StageOrApplyFullNameChangeAsync(
            userId,
            current.FullName,
            fullName,
            cancellationToken);

        var updated = pendingNameReview
            ? current with { PendingNameReview = true }
            : await _store.UpdateFullNameAsync(userId, fullName, cancellationToken) ?? throw UnidentifiedUser();

        if (addressValues is null)
        {
            return updated;
        }

        updated = await _store.UpdateCustomerAddressAsync(
                userId,
                new(
                    addressValues.Country,
                    addressValues.State,
                    addressValues.City,
                    addressValues.PinCode,
                    addressValues.Area,
                    addressValues.Road,
                    addressValues.Building,
                    addressValues.Landmark),
                addressValues.DisplayAddress,
                cancellationToken)
            ?? throw UnidentifiedUser();

        return pendingNameReview ? updated with { PendingNameReview = true } : updated;
    }

    private async Task<PostalAddressValues?> NormalizeCustomerAddressAsync(
        string userId,
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Address is null)
        {
            return null;
        }

        var user = await _identityAccountService.FindByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw UnidentifiedUser();
        }

        if (user.Role != UserRoleNames.Customer)
        {
            throw new RequestValidationException("Only customers can save a profile address.");
        }

        return PostalAddressRules.IsBlank(request.Address)
            ? PostalAddressRules.Empty()
            : PostalAddressRules.Normalize(request.Address);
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
