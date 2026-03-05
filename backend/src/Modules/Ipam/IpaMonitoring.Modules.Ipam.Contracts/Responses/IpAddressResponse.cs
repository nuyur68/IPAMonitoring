namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record IpAddressResponse(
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
