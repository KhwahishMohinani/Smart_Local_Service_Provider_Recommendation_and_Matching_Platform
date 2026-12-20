namespace SmartService.Domain.Entities;

public sealed class Service
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal CustomerPrice { get; set; }

    public decimal KitDeduction { get; set; }

    public bool IsActive { get; set; } = true;

    public ServiceCategory Category { get; set; } = null!;

    public ICollection<ProviderService> ProviderServices { get; set; } = new List<ProviderService>();
}
