namespace SmartService.Application.Auth;

public interface IIdentityAccountService
{
    Task<AuthenticatedUser?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<AuthenticatedUser?> FindByIdAsync(string userId, CancellationToken cancellationToken);

    Task<PasswordCheckResult> CheckPasswordAsync(string userId, string password, CancellationToken cancellationToken);

    Task<IdentityOperationResult> CreateUserAsync(
        string fullName,
        string email,
        string mobileNumber,
        string password,
        string role,
        CancellationToken cancellationToken);
}

public sealed record IdentityOperationResult(bool Succeeded, IReadOnlyList<string> Errors);

public enum PasswordCheckResult
{
    Succeeded,
    Failed,
    LockedOut
}
