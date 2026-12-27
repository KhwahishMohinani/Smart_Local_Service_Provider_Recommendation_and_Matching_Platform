namespace SmartService.Application.Auth.Exceptions;

public sealed class RegistrationFailedException : Exception
{
    public RegistrationFailedException(string message)
        : base(message)
    {
        Errors = [message];
    }

    public RegistrationFailedException(IReadOnlyList<string> errors)
        : base(string.Join(" ", errors))
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }
}
