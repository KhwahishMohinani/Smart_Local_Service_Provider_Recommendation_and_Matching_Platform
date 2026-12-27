using SmartService.Application.Account.Dtos;

namespace SmartService.Application.Account;

public interface IAccountProfileService
{
    Task<AccountProfileResponse> GetOwnProfileAsync(string userId, CancellationToken cancellationToken);

    Task<AccountProfileResponse> UpdateOwnProfileAsync(
        string userId,
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken);
}
