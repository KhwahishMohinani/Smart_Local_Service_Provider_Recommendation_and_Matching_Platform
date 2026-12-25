namespace SmartService.Application.Providers.Dtos;

public sealed record UpdateProviderIdentityRequest(
    string DocumentType,
    string DocumentNumber,
    string? OriginalFileName,
    Stream? FileContent,
    long? FileLength);
