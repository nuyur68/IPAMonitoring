namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record IpAddressResponse(
    Guid Id,
    string Address,
    Guid PrefixId,
    string Prefix,
    string DnsName,
    string Vrf,
    string Service,
    string Description);
