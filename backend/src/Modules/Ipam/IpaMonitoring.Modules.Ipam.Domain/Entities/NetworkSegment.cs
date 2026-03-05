namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class NetworkSegment
{
    public NetworkSegment(
        Guid id,
        string cidr,
        string vrf,
        string site,
        string tenant,
        int usedAddresses,
        int totalAddresses)
    {
        if (string.IsNullOrWhiteSpace(cidr))
        {
            throw new ArgumentException("CIDR cannot be empty.", nameof(cidr));
        }

        if (totalAddresses <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAddresses), "Total addresses must be greater than zero.");
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Cidr = cidr.Trim();
        Vrf = string.IsNullOrWhiteSpace(vrf) ? "global" : vrf.Trim();
        Site = string.IsNullOrWhiteSpace(site) ? "undefined" : site.Trim();
        Tenant = string.IsNullOrWhiteSpace(tenant) ? "shared" : tenant.Trim();
        UsedAddresses = Math.Clamp(usedAddresses, 0, totalAddresses);
        TotalAddresses = totalAddresses;
    }

    public Guid Id { get; }

    public string Cidr { get; }

    public string Vrf { get; }

    public string Site { get; }

    public string Tenant { get; }

    public int UsedAddresses { get; }

    public int TotalAddresses { get; }

    public int FreeAddresses => TotalAddresses - UsedAddresses;

    public double UtilizationPercent => Math.Round((double)UsedAddresses / TotalAddresses * 100, 2);
}
