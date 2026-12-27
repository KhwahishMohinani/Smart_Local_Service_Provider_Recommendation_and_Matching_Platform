namespace SmartService.Domain.Entities;

public sealed class ProviderCategory
{
    public int Id { get; set; }

    public int ProviderId { get; set; }

    public int CategoryId { get; set; }

    public int ExperienceYears { get; set; }

    public ProviderProfile Provider { get; set; } = null!;

    public ServiceCategory Category { get; set; } = null!;
}
