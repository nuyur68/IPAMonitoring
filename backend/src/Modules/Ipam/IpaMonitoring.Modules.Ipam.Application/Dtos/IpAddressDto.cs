namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record IpAddressDto(
    Guid Id,
    string Address,
    Guid PrefixId,
    string PrefixCidr,
    Guid VrfId,
    string VrfName,
    string Role,
    string Status,
    string DnsName,
    string Description);
