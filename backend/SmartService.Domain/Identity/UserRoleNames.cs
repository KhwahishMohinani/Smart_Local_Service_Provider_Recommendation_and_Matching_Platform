using SmartService.Domain.Enums;

namespace SmartService.Domain.Identity;

public static class UserRoleNames
{
    public const string Customer = nameof(UserRole.Customer);
    public const string Provider = nameof(UserRole.Provider);
    public const string Admin = nameof(UserRole.Admin);

    public static readonly string[] All = [Customer, Provider, Admin];

    public static bool CanSelfRegister(string? role)
    {
        return role is Customer or Provider;
    }
}
