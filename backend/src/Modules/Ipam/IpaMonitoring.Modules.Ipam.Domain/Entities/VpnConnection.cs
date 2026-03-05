namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class VpnConnection
{
    public VpnConnection(
        Guid id,
        string name,
        string vpnType,
        string localEndpoint,
        string remoteEndpoint,
        string status,
        Guid regionId)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (regionId == Guid.Empty) throw new ArgumentException("Region id is required.", nameof(regionId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = name.Trim();
        VpnType = string.IsNullOrWhiteSpace(vpnType) ? "ipsec" : vpnType.Trim();
        LocalEndpoint = string.IsNullOrWhiteSpace(localEndpoint) ? "0.0.0.0" : localEndpoint.Trim();
        RemoteEndpoint = string.IsNullOrWhiteSpace(remoteEndpoint) ? "0.0.0.0" : remoteEndpoint.Trim();
        Status = string.IsNullOrWhiteSpace(status) ? "active" : status.Trim();
        RegionId = regionId;
    }

    public Guid Id { get; }

    public string Name { get; }

    public string VpnType { get; }

    public string LocalEndpoint { get; }

    public string RemoteEndpoint { get; }

    public string Status { get; }

    public Guid RegionId { get; }
}
