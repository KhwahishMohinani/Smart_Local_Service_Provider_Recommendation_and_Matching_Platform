using Microsoft.AspNetCore.Identity;
using SmartService.Application.Auth;
using SmartService.Domain.Identity;
using SmartService.Infrastructure.Persistence;

namespace SmartService.Infrastructure.Identity;

public sealed class IdentityAccountService : IIdentityAccountService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;

    public IdentityAccountService(UserManager<ApplicationUser> userManager, ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    public async Task<AuthenticatedUser?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(email);
        return user is null ? null : await MapUserAsync(user);
    }

    public async Task<AuthenticatedUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user is null ? null : await MapUserAsync(user);
    }

    public async Task<PasswordCheckResult> CheckPasswordAsync(
        string userId,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return PasswordCheckResult.Failed;
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return PasswordCheckResult.LockedOut;
        }

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            await _userManager.AccessFailedAsync(user);
            return await _userManager.IsLockedOutAsync(user)
                ? PasswordCheckResult.LockedOut
                : PasswordCheckResult.Failed;
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return PasswordCheckResult.Succeeded;
    }

    public async Task<IdentityOperationResult> CreateUserAsync(
        string fullName,
        string email,
        string mobileNumber,
        string password,
        string role,
        CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            PhoneNumber = mobileNumber,
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            return new IdentityOperationResult(false, createResult.Errors.Select(error => error.Description).ToArray());
        }

        IdentityResult roleResult;
        try
        {
            roleResult = await _userManager.AddToRoleAsync(user, role);
        }
        catch (InvalidOperationException exception)
        {
            roleResult = IdentityResult.Failed(new IdentityError { Description = exception.Message });
        }

        if (!roleResult.Succeeded)
        {
            return new IdentityOperationResult(false, roleResult.Errors.Select(error => error.Description).ToArray());
        }

        await transaction.CommitAsync(cancellationToken);
        return new IdentityOperationResult(true, []);
    }

    private async Task<AuthenticatedUser> MapUserAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? UserRoleNames.Customer;

        return new AuthenticatedUser(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            role,
            user.IsActive,
            user.SecurityStamp ?? string.Empty);
    }
}
