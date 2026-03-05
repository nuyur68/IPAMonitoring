namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class DevicePowerFeed
{
    public DevicePowerFeed(
        Guid id,
        Guid deviceId,
        string feedName,
        string source,
        int voltage,
        int powerWatts,
        bool isRedundant)
    {
        if (deviceId == Guid.Empty) throw new ArgumentException("Device id is required.", nameof(deviceId));
        if (string.IsNullOrWhiteSpace(feedName)) throw new ArgumentException("Feed name is required.", nameof(feedName));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        DeviceId = deviceId;
        FeedName = feedName.Trim();
        Source = string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim();
        Voltage = Math.Max(0, voltage);
        PowerWatts = Math.Max(0, powerWatts);
        IsRedundant = isRedundant;
    }

    public Guid Id { get; }

    public Guid DeviceId { get; }

    public string FeedName { get; }

    public string Source { get; }

    public int Voltage { get; }

    public int PowerWatts { get; }

    public bool IsRedundant { get; }
}
