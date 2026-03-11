namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record IpAddressDto(
    Guid Id,
    string Address,
    Guid PrefixId,
    string Prefix,
    string DnsName,
    string Vrf,
    string Service,
    string Description);
