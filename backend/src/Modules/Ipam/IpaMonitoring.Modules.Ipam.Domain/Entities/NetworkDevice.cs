using IpaMonitoring.Modules.Ipam.Domain.Enums;

namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class NetworkDevice
{
    public NetworkDevice(
        Guid id,
        string name,
        DeviceCategory category,
        string vendor,
        string model,
        Guid regionId,
        Guid? rackId,
        string managementIp,
        string status)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (regionId == Guid.Empty) throw new ArgumentException("Region id is required.", nameof(regionId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = name.Trim();
        Category = category;
        Vendor = string.IsNullOrWhiteSpace(vendor) ? "unknown" : vendor.Trim();
        Model = string.IsNullOrWhiteSpace(model) ? "unknown" : model.Trim();
        RegionId = regionId;
        RackId = rackId;
        ManagementIp = string.IsNullOrWhiteSpace(managementIp) ? "0.0.0.0" : managementIp.Trim();
        Status = string.IsNullOrWhiteSpace(status) ? "active" : status.Trim();
    }

    public Guid Id { get; }

    public string Name { get; }

    public DeviceCategory Category { get; }

    public string Vendor { get; }

    public string Model { get; }

    public Guid RegionId { get; }

    public Guid? RackId { get; }

    public string ManagementIp { get; }

    public string Status { get; }
}
