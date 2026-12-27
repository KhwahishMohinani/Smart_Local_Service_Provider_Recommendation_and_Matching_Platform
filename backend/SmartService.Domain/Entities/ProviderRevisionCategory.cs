namespace SmartService.Domain.Entities;

public sealed class ProviderRevisionCategory
{
    public int Id { get; set; }

    public int RevisionId { get; set; }

    public int CategoryId { get; set; }

    public int ExperienceYears { get; set; }

    public ProviderProfileRevision Revision { get; set; } = null!;

    public ServiceCategory Category { get; set; } = null!;
}
