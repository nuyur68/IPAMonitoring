namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class Vlan
{
    public Vlan(
        Guid id,
        int number,
        string name,
        string site,
        Guid? vrfId = null,
        string? description = null)
    {
        if (number is < 1 or > 4094)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "VLAN number must be between 1 and 4094.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("VLAN name cannot be empty.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(site))
        {
            throw new ArgumentException("Site cannot be empty.", nameof(site));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Number = number;
        Name = name.Trim();
        Site = site.Trim();
        VrfId = vrfId;
        Description = description?.Trim() ?? string.Empty;
    }

    public Guid Id { get; }

    public int Number { get; }

    public string Name { get; }

    public string Site { get; }

    public Guid? VrfId { get; }

    public string Description { get; }
}
