namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class Vrf
{
    public Vrf(Guid id, string name, string routeDistinguisher, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("VRF name cannot be empty.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(routeDistinguisher))
        {
            throw new ArgumentException("Route distinguisher cannot be empty.", nameof(routeDistinguisher));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = name.Trim();
        RouteDistinguisher = routeDistinguisher.Trim();
        Description = description?.Trim() ?? string.Empty;
    }

    public Guid Id { get; }

    public string Name { get; }

    public string RouteDistinguisher { get; }

    public string Description { get; }
}
