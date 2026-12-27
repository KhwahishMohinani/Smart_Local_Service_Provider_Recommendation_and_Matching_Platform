namespace SmartService.Application.Providers.Dtos;

public sealed record AdminProviderSummaryResponse(
    int Id,
    string BusinessName,
    string Address,
    string VerificationStatus,
    bool IsActive,
    int OfferedServiceCount,
    int ProfileVersion,
    bool HasPendingRevision,
    bool IsResubmission,
    DateTime? SubmittedAtUtc);
