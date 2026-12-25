using System.Text.RegularExpressions;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Auth.Exceptions;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Identity;

namespace SmartService.Application.Auth;

public sealed partial class AuthService : IAuthService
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

        var email = request.Email.Trim();

        var existingUser = await _identityAccountService.FindByEmailAsync(email, cancellationToken);
        if (existingUser is not null)
        {
            throw new RegistrationFailedException("An account with this email already exists.");
        }

        var createResult = await _identityAccountService.CreateUserAsync(
            request.FullName.Trim(),
            email,
            request.MobileNumber.Trim(),
            request.Password,
            request.Role,
            cancellationToken);

        if (!createResult.Succeeded)
        {
            throw new RegistrationFailedException(createResult.Errors);
        }

        var createdUser = await _identityAccountService.FindByEmailAsync(email, cancellationToken)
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

        var passwordCheck = await _identityAccountService.CheckPasswordAsync(
            user.Id,
            request.Password,
            cancellationToken);

        if (passwordCheck == PasswordCheckResult.LockedOut)
        {
            throw new AuthenticationFailedException(
                "This account is temporarily locked after too many failed sign-in attempts. Try again later.");
        }

        if (passwordCheck != PasswordCheckResult.Succeeded)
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

        if (request.FullName.Trim().Length > UserConstraints.FullNameMaxLength)
        {
            throw new RequestValidationException(
                $"Full name must be {UserConstraints.FullNameMaxLength} characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new RequestValidationException("Email and password are required.");
        }

        ValidateMobileNumber(request.MobileNumber);

        if (!UserRoleNames.CanSelfRegister(request.Role))
        {
            throw new RegistrationFailedException("Accounts can only be registered as Customer or Provider.");
        }
    }

    private static void ValidateMobileNumber(string? mobileNumber)
    {
        if (string.IsNullOrWhiteSpace(mobileNumber))
        {
            throw new RequestValidationException("Mobile number is required.");
        }

        if (!MobileNumberPattern().IsMatch(mobileNumber.Trim()))
        {
            throw new RequestValidationException("Enter a valid mobile number with 10 to 15 digits.");
        }
    }

    [GeneratedRegex(@"^\+?[0-9]{10,15}$")]
    private static partial Regex MobileNumberPattern();
}
