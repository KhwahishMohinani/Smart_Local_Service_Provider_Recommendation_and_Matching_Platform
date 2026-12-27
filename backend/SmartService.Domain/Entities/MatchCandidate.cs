using SmartService.Domain.Enums;

namespace SmartService.Domain.Entities;

public sealed class MatchCandidate
{
    public int Id { get; set; }

    public int ServiceRequestId { get; set; }

    public int ProviderProfileId { get; set; }

    public int MatchingRound { get; set; }

    public int Rank { get; set; }

    public int MatchScore { get; set; }

    public decimal DistanceKm { get; set; }

    /// <summary>
    /// Newline-separated reasons shown to the customer once this provider accepts.
    /// </summary>
    public string Reasons { get; set; } = string.Empty;

    public MatchCandidateStatus Status { get; set; } = MatchCandidateStatus.Pending;

    public ServiceRequest ServiceRequest { get; set; } = null!;

    public ProviderProfile ProviderProfile { get; set; } = null!;
}
