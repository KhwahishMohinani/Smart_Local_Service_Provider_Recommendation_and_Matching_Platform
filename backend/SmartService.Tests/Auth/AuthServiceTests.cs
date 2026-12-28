using SmartService.Application.Auth;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Auth.Exceptions;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Identity;

namespace SmartService.Tests.Auth;

public sealed class AuthServiceTests
{
    private readonly FakeIdentityAccountService _identityAccountService = new();
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _authService = new AuthService(_identityAccountService, new FakeJwtTokenGenerator());
    }

    [Fact]
    public async Task LoginAsync_ReturnsToken_WhenCredentialsAreValid()
    {
        _identityAccountService.AddUser(CreateUser("user-1", "Demo Customer", "customer@company.com", UserRoleNames.Customer));

        var response = await _authService.LoginAsync(
            new LoginRequest("customer@company.com", "P@55word12345"),
            CancellationToken.None);

        Assert.Equal("customer@company.com", response.Email);
        Assert.Equal(UserRoleNames.Customer, response.Role);
        Assert.False(string.IsNullOrWhiteSpace(response.Token));
    }

    [Fact]
    public async Task LoginAsync_Throws_WhenPasswordIsWrong()
    {
        _identityAccountService.AddUser(CreateUser("user-1", "Demo Customer", "customer@company.com", UserRoleNames.Customer));

        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _authService.LoginAsync(new LoginRequest("customer@company.com", "wrong-password"), CancellationToken.None));

        Assert.Equal("Invalid email or password.", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_Throws_WhenAccountIsInactive()
    {
        _identityAccountService.AddUser(CreateUser(
            "user-1",
            "Demo Customer",
            "customer@company.com",
            UserRoleNames.Customer,
            isActive: false));

        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _authService.LoginAsync(new LoginRequest("customer@company.com", "P@55word12345"), CancellationToken.None));

        Assert.Equal("This account is inactive.", exception.Message);
    }

    [Fact]
    public async Task RegisterAsync_Throws_WhenRoleIsAdmin()
    {
        var exception = await Assert.ThrowsAsync<RegistrationFailedException>(() =>
            _authService.RegisterAsync(
                new RegisterRequest("New Admin", "new-admin@company.com", "9876543210", "P@55word12345", UserRoleNames.Admin),
                CancellationToken.None));

        Assert.Contains("Customer or Provider", exception.Message);
    }

    [Fact]
    public async Task RegisterAsync_CreatesCustomer_WhenRequestIsValid()
    {
        var response = await _authService.RegisterAsync(
            new RegisterRequest("Aarav Sharma", "aarav@example.com", "9876543210", "P@55word12345", UserRoleNames.Customer),
            CancellationToken.None);

        Assert.Equal("aarav@example.com", response.Email);
        Assert.Equal(UserRoleNames.Customer, response.Role);
        Assert.Equal("Aarav Sharma", response.FullName);
    }

    [Fact]
    public async Task RegisterAsync_Throws_WhenMobileNumberIsMissing()
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _authService.RegisterAsync(
                new RegisterRequest("Aarav Sharma", "aarav@example.com", " ", "P@55word12345", UserRoleNames.Customer),
                CancellationToken.None));

        Assert.Equal("Mobile number is required.", exception.Message);
    }

    [Theory]
    [InlineData("abc9876543210")]
    [InlineData("98765-43210")]
    [InlineData("12345")]
    public async Task RegisterAsync_Throws_WhenMobileNumberIsInvalid(string mobileNumber)
    {
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _authService.RegisterAsync(
                new RegisterRequest("Aarav Sharma", "aarav@example.com", mobileNumber, "P@55word12345", UserRoleNames.Customer),
                CancellationToken.None));
    }

    [Fact]
    public async Task RegisterAsync_Throws_WhenFullNameIsTooLong()
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _authService.RegisterAsync(
                new RegisterRequest(
                    new string('a', UserConstraints.FullNameMaxLength + 1),
                    "aarav@example.com",
                    "9876543210",
                    "P@55word12345",
                    UserRoleNames.Customer),
                CancellationToken.None));

        Assert.Contains(UserConstraints.FullNameMaxLength.ToString(), exception.Message);
    }

    [Fact]
    public async Task RegisterAsync_UsesTrimmedEmail_ForLookupAndCreation()
    {
        var response = await _authService.RegisterAsync(
            new RegisterRequest("Aarav Sharma", "  aarav@example.com ", "9876543210", "P@55word12345", UserRoleNames.Customer),
            CancellationToken.None);

        Assert.Equal("aarav@example.com", response.Email);
    }

    [Fact]
    public async Task RegisterAsync_Throws_WhenTrimmedEmailAlreadyExists()
    {
        _identityAccountService.AddUser(CreateUser("user-1", "Existing", "aarav@example.com", UserRoleNames.Customer));

        await Assert.ThrowsAsync<RegistrationFailedException>(() =>
            _authService.RegisterAsync(
                new RegisterRequest("Aarav Sharma", " aarav@example.com", "9876543210", "P@55word12345", UserRoleNames.Customer),
                CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_Throws_WhenAccountIsLockedOut()
    {
        _identityAccountService.AddUser(CreateUser("user-1", "Demo Customer", "customer@company.com", UserRoleNames.Customer));
        _identityAccountService.LockOut("user-1");

        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _authService.LoginAsync(new LoginRequest("customer@company.com", "P@55word12345"), CancellationToken.None));

        Assert.Contains("locked", exception.Message);
    }

    private static AuthenticatedUser CreateUser(
        string id,
        string fullName,
        string email,
        string role,
        bool isActive = true)
    {
        return new AuthenticatedUser(id, fullName, email, role, isActive, "test-security-stamp");
    }

    private sealed class FakeJwtTokenGenerator : IJwtTokenGenerator
    {
        public AccessToken Generate(AuthenticatedUser user)
        {
            return new AccessToken($"token-for-{user.Id}", DateTime.UtcNow.AddHours(1));
        }
    }

    private sealed class FakeIdentityAccountService : IIdentityAccountService
    {
        private readonly Dictionary<string, AuthenticatedUser> _usersByEmail = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _passwordsByUserId = new();
        private readonly HashSet<string> _lockedOutUserIds = new();

        public void AddUser(AuthenticatedUser user, string password = "P@55word12345")
        {
            _usersByEmail[user.Email] = user;
            _passwordsByUserId[user.Id] = password;
        }

        public Task<AuthenticatedUser?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            _usersByEmail.TryGetValue(email, out var user);
            return Task.FromResult(user);
        }

        public Task<AuthenticatedUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
        {
            var user = _usersByEmail.Values.FirstOrDefault(account => account.Id == userId);
            return Task.FromResult(user);
        }

        public void LockOut(string userId)
        {
            _lockedOutUserIds.Add(userId);
        }

        public Task<PasswordCheckResult> CheckPasswordAsync(string userId, string password, CancellationToken cancellationToken)
        {
            if (_lockedOutUserIds.Contains(userId))
            {
                return Task.FromResult(PasswordCheckResult.LockedOut);
            }

            var matches = _passwordsByUserId.TryGetValue(userId, out var storedPassword)
                && storedPassword == password;
            return Task.FromResult(matches ? PasswordCheckResult.Succeeded : PasswordCheckResult.Failed);
        }

        public Task<IdentityOperationResult> CreateUserAsync(
            string fullName,
            string email,
            string mobileNumber,
            string password,
            string role,
            CancellationToken cancellationToken)
        {
            var user = new AuthenticatedUser(Guid.NewGuid().ToString(), fullName, email, role, true, "test-security-stamp");
            AddUser(user, password);
            return Task.FromResult(new IdentityOperationResult(true, []));
        }
    }
}
