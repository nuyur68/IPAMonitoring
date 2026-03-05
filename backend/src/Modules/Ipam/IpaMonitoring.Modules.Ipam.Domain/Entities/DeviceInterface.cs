namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class DeviceInterface
{
    public DeviceInterface(
        Guid id,
        Guid deviceId,
        string name,
        string interfaceType,
        int speedMbps,
        bool isUp,
        string? connectedTo = null)
    {
        if (deviceId == Guid.Empty) throw new ArgumentException("Device id is required.", nameof(deviceId));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        DeviceId = deviceId;
        Name = name.Trim();
        InterfaceType = string.IsNullOrWhiteSpace(interfaceType) ? "ethernet" : interfaceType.Trim();
        SpeedMbps = Math.Max(0, speedMbps);
        IsUp = isUp;
        ConnectedTo = connectedTo?.Trim() ?? string.Empty;
    }

    public Guid Id { get; }

    public Guid DeviceId { get; }

    public string Name { get; }

    public string InterfaceType { get; }

    public int SpeedMbps { get; }

    public bool IsUp { get; }

    public string ConnectedTo { get; }
}
