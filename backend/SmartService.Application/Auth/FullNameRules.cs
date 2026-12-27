using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Identity;

namespace SmartService.Application.Auth;

public static class FullNameRules
{
    /// <summary>Validates a full name and returns its trimmed value.</summary>
    public static string Normalize(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new RequestValidationException("Full name is required.");
        }

        var trimmed = fullName.Trim();
        if (trimmed.Length > UserConstraints.FullNameMaxLength)
        {
            throw new RequestValidationException(
                $"Full name must be {UserConstraints.FullNameMaxLength} characters or fewer.");
        }

        return trimmed;
    }
}
