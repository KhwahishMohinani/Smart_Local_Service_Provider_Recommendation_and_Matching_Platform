using SmartService.Application.Common;

namespace SmartService.Application.Auth;

public interface IPasswordResetStore
{
    /// <summary>
    /// Returns a URL-safe reset token, or null when the account cannot reset its password.
    /// </summary>
    Task<string?> CreateTokenAsync(string userId, CancellationToken cancellationToken);

    Task<PasswordResetResult> ResetPasswordAsync(
        string userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}

public sealed record PasswordResetResult(bool Succeeded, bool IsTokenInvalid, IReadOnlyList<string> Errors)
{
    public static PasswordResetResult Success { get; } = new(true, false, []);

    public static PasswordResetResult InvalidToken { get; } = new(false, true, []);

    public static PasswordResetResult Rejected(IReadOnlyList<string> errors) => new(false, false, errors);
}
