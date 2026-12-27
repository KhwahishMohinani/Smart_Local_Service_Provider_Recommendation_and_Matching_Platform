namespace SmartService.Domain.Entities;

public sealed class ServiceCategory
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 400;

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<Service> Services { get; set; } = new List<Service>();
}
