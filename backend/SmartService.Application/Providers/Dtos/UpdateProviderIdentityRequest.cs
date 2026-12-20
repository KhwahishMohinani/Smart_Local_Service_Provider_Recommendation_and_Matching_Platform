namespace SmartService.Application.Providers.Dtos;

public sealed record UpdateProviderIdentityRequest(
    string DocumentType,
    string DocumentNumber,
    string? OriginalFileName,
    string? ContentType,
    Stream? FileContent,
    long? FileLength);
