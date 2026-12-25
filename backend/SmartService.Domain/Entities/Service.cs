namespace SmartService.Domain.Entities;

public sealed class Service
{
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 400;

    public int Id { get; set; }

    public int CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal CustomerPrice { get; set; }

    public bool IsActive { get; set; } = true;

    public ServiceCategory Category { get; set; } = null!;

    public ICollection<ProviderService> ProviderServices { get; set; } = new List<ProviderService>();
}
