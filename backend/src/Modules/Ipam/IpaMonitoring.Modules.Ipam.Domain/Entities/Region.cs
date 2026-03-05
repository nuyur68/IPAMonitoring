namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class Region
{
    public Region(
        Guid id,
        string name,
        string code,
        string country,
        string city,
        string address,
        Guid? parentRegionId = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Code is required.", nameof(code));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = name.Trim();
        Code = code.Trim();
        Country = string.IsNullOrWhiteSpace(country) ? "Unknown" : country.Trim();
        City = string.IsNullOrWhiteSpace(city) ? "Unknown" : city.Trim();
        Address = string.IsNullOrWhiteSpace(address) ? "Unknown" : address.Trim();
        ParentRegionId = parentRegionId;
    }

    public Guid Id { get; }

    public string Name { get; }

    public string Code { get; }

    public string Country { get; }

    public string City { get; }

    public string Address { get; }

    public Guid? ParentRegionId { get; }
}
