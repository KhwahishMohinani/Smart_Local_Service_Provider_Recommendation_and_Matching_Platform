using SmartService.Application.Auth.Dtos;
using SmartService.Application.Auth.Exceptions;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Identity;

namespace SmartService.Application.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IIdentityAccountService _identityAccountService;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        IIdentityAccountService identityAccountService,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _identityAccountService = identityAccountService;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        ValidateRegistration(request);

        var existingUser = await _identityAccountService.FindByEmailAsync(request.Email, cancellationToken);
        if (existingUser is not null)
        {
            throw new RegistrationFailedException("An account with this email already exists.");
        }

        var createResult = await _identityAccountService.CreateUserAsync(
            request.FullName.Trim(),
            request.Email.Trim(),
            NormalizeMobileNumber(request.MobileNumber),
            request.Password,
            request.Role,
            cancellationToken);

        if (!createResult.Succeeded)
        {
            throw new RegistrationFailedException(createResult.Errors);
        }

        var createdUser = await _identityAccountService.FindByEmailAsync(request.Email, cancellationToken)
            ?? throw new RegistrationFailedException("The account was created but could not be loaded.");

        return CreateAuthResponse(createdUser);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        ValidateLogin(request);

        var user = await _identityAccountService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null)
        {
            throw new AuthenticationFailedException("Invalid email or password.");
        }

        var passwordMatches = await _identityAccountService.CheckPasswordAsync(
            user.Id,
            request.Password,
            cancellationToken);

        if (!passwordMatches)
        {
            throw new AuthenticationFailedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new AuthenticationFailedException("This account is inactive.");
        }

        return CreateAuthResponse(user);
    }

    public async Task<CurrentUserResponse> GetCurrentUserAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new AuthenticationFailedException("The current user could not be identified.");
        }

        var user = await _identityAccountService.FindByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new AuthenticationFailedException("The current user could not be identified.");
        }

        return new CurrentUserResponse(user.Id, user.FullName, user.Email, user.Role);
    }

    private AuthResponse CreateAuthResponse(AuthenticatedUser user)
    {
        var accessToken = _jwtTokenGenerator.Generate(user);
        return new AuthResponse(
            accessToken.Value,
            accessToken.ExpiresAtUtc,
            user.Id,
            user.FullName,
            user.Email,
            user.Role);
    }

    private static void ValidateLogin(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new RequestValidationException("Email and password are required.");
        }
    }

    private static void ValidateRegistration(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new RequestValidationException("Full name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new RequestValidationException("Email and password are required.");
        }

        NormalizeMobileNumber(request.MobileNumber);

        if (!UserRoleNames.CanSelfRegister(request.Role))
        {
            throw new RegistrationFailedException("Accounts can only be registered as Customer or Provider.");
        }
    }

    private static string NormalizeMobileNumber(string? mobileNumber)
    {
        if (string.IsNullOrWhiteSpace(mobileNumber))
        {
            throw new RequestValidationException("Mobile number is required.");
        }

        var trimmed = mobileNumber.Trim();
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length is < 10 or > 15)
        {
            throw new RequestValidationException("Enter a valid mobile number.");
        }

        return trimmed.StartsWith('+') ? $"+{digits}" : digits;
    }
}
