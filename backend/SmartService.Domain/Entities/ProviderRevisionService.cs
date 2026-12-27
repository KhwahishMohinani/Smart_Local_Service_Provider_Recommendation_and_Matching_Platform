namespace SmartService.Domain.Entities;

public sealed class ProviderRevisionService
{
    public int Id { get; set; }

    public int RevisionId { get; set; }

    public int ServiceId { get; set; }

    public decimal IndicativePrice { get; set; }

    public ProviderProfileRevision Revision { get; set; } = null!;

    public Service Service { get; set; } = null!;
}
