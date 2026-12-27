using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

public sealed class ProviderVerificationEvent
{
    public const int ReasonMaxLength = 500;

    public int Id { get; set; }

    public int ProviderId { get; set; }

    public ProviderVerificationAction Action { get; set; }

    public bool IsRevision { get; set; }

    public string? Reason { get; set; }

    public string ActorUserId { get; set; } = string.Empty;

    public string ActorName { get; set; } = string.Empty;

    public DateTime OccurredAtUtc { get; set; }

    public ProviderProfile Provider { get; set; } = null!;
}
