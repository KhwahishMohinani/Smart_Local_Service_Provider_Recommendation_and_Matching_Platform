using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

public sealed class RequestOffer
{
    public int Id { get; set; }

    public int ServiceRequestId { get; set; }

    public int ProviderProfileId { get; set; }

    public int MatchCandidateId { get; set; }

    public RequestOfferStatus Status { get; set; } = RequestOfferStatus.Offered;

    public DateTime OfferedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    public ServiceRequest ServiceRequest { get; set; } = null!;

    public ProviderProfile ProviderProfile { get; set; } = null!;

    public MatchCandidate MatchCandidate { get; set; } = null!;
}
