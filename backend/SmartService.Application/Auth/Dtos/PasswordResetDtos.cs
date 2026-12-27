namespace SmartService.Application.Auth.Dtos;

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string UserId, string Token, string NewPassword);
