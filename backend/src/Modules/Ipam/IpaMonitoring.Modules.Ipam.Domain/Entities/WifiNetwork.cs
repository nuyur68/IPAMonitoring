namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class WifiNetwork
{
    public WifiNetwork(
        Guid id,
        string ssid,
        Guid regionId,
        string security,
        Guid? vlanId,
        string controller,
        string coverageZone)
    {
        if (string.IsNullOrWhiteSpace(ssid)) throw new ArgumentException("SSID is required.", nameof(ssid));
        if (regionId == Guid.Empty) throw new ArgumentException("Region id is required.", nameof(regionId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Ssid = ssid.Trim();
        RegionId = regionId;
        Security = string.IsNullOrWhiteSpace(security) ? "WPA2" : security.Trim();
        VlanId = vlanId;
        Controller = string.IsNullOrWhiteSpace(controller) ? "unknown" : controller.Trim();
        CoverageZone = string.IsNullOrWhiteSpace(coverageZone) ? "unknown" : coverageZone.Trim();
    }

    public Guid Id { get; }

    public string Ssid { get; }

    public Guid RegionId { get; }

    public string Security { get; }

    public Guid? VlanId { get; }

    public string Controller { get; }

    public string CoverageZone { get; }
}
