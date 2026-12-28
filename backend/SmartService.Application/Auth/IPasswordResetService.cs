using SmartService.Application.Auth.Dtos;

namespace SmartService.Application.Auth;

public interface IPasswordResetService
{
    Task RequestResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}
