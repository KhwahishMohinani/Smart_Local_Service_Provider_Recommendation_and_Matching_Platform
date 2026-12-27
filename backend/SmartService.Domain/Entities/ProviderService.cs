namespace SmartService.Domain.Entities;

public sealed class ProviderService
{
    public int Id { get; set; }

    public int ProviderId { get; set; }

    public int ServiceId { get; set; }

    public decimal IndicativePrice { get; set; }

    public bool IsActive { get; set; } = true;

    public ProviderProfile Provider { get; set; } = null!;

    public Service Service { get; set; } = null!;
}
