using IpaMonitoring.Modules.Ipam.Domain.Enums;

namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class Prefix
{
    public Prefix(
        Guid id,
        string cidr,
        Guid vrfId,
        string site,
        string tenant,
        PrefixStatus status,
        int totalAddresses,
        int usedAddresses,
        Guid? vlanId = null)
    {
        if (string.IsNullOrWhiteSpace(cidr))
        {
            throw new ArgumentException("CIDR cannot be empty.", nameof(cidr));
        }

        if (vrfId == Guid.Empty)
        {
            throw new ArgumentException("VRF id cannot be empty.", nameof(vrfId));
        }

        if (string.IsNullOrWhiteSpace(site))
        {
            throw new ArgumentException("Site cannot be empty.", nameof(site));
        }

        if (string.IsNullOrWhiteSpace(tenant))
        {
            throw new ArgumentException("Tenant cannot be empty.", nameof(tenant));
        }

        if (totalAddresses <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAddresses), "Total addresses must be greater than zero.");
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Cidr = cidr.Trim();
        VrfId = vrfId;
        Site = site.Trim();
        Tenant = tenant.Trim();
        Status = status;
        TotalAddresses = totalAddresses;
        UsedAddresses = Math.Clamp(usedAddresses, 0, totalAddresses);
        VlanId = vlanId;
    }

    public Guid Id { get; }

    public string Cidr { get; }

    public Guid VrfId { get; }

    public Guid? VlanId { get; }

    public string Site { get; }

    public string Tenant { get; }

    public PrefixStatus Status { get; }

    public int TotalAddresses { get; }

    public int UsedAddresses { get; }

    public int FreeAddresses => TotalAddresses - UsedAddresses;

    public double UtilizationPercent => Math.Round((double)UsedAddresses / TotalAddresses * 100, 2);
}
