using IpaMonitoring.Modules.Ipam.Domain.Enums;

namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class IpAddress
{
    public IpAddress(
        Guid id,
        string address,
        Guid prefixId,
        Guid vrfId,
        IpAddressRole role,
        IpAddressStatus status,
        string? dnsName = null,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("Address cannot be empty.", nameof(address));
        }

        if (prefixId == Guid.Empty)
        {
            throw new ArgumentException("Prefix id cannot be empty.", nameof(prefixId));
        }

        if (vrfId == Guid.Empty)
        {
            throw new ArgumentException("VRF id cannot be empty.", nameof(vrfId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Address = address.Trim();
        PrefixId = prefixId;
        VrfId = vrfId;
        Role = role;
        Status = status;
        DnsName = dnsName?.Trim() ?? string.Empty;
        Description = description?.Trim() ?? string.Empty;
    }

    public Guid Id { get; }

    public string Address { get; }

    public Guid PrefixId { get; }

    public Guid VrfId { get; }

    public IpAddressRole Role { get; }

    public IpAddressStatus Status { get; }

    public string DnsName { get; }

    public string Description { get; }
}
