using SmartService.Application.Auth.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Notifications;

namespace SmartService.Application.Auth;

public sealed class PasswordResetService : IPasswordResetService
{
    private readonly IIdentityAccountService _identityAccountService;
    private readonly IPasswordResetStore _passwordResetStore;
    private readonly IEmailNotificationService _notifications;

    public PasswordResetService(
        IIdentityAccountService identityAccountService,
        IPasswordResetStore passwordResetStore,
        IEmailNotificationService notifications)
    {
        _identityAccountService = identityAccountService;
        _passwordResetStore = passwordResetStore;
        _notifications = notifications;
    }

    public async Task RequestResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new RequestValidationException("Email is required.");
        }

        // Unknown and inactive accounts get the same response, so this cannot reveal who has an account.
        var user = await _identityAccountService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is { IsActive: true })
        {
            await _notifications.PasswordResetRequestedAsync(user.Id, cancellationToken);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Token))
        {
            throw new RequestValidationException(PasswordResetRules.InvalidLinkMessage);
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword))
        {
            throw new RequestValidationException("New password is required.");
        }

        await using var transaction = await _passwordResetStore.BeginTransactionAsync(cancellationToken);
        var result = await _passwordResetStore.ResetPasswordAsync(
            request.UserId,
            request.Token,
            request.NewPassword,
            cancellationToken);

        if (result.IsTokenInvalid)
        {
            throw new RequestValidationException(PasswordResetRules.InvalidLinkMessage);
        }

        if (!result.Succeeded)
        {
            throw new RequestValidationException(string.Join(" ", result.Errors));
        }

        await _notifications.PasswordChangedAsync(request.UserId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
