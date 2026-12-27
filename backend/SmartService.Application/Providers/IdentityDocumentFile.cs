namespace SmartService.Application.Providers;

public sealed record IdentityDocumentFile(
    Stream Content,
    string ContentType,
    string FileName);
