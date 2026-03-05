namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record VpnConnectionDto(
    Guid Id,
    string Name,
    string VpnType,
    string LocalEndpoint,
    string RemoteEndpoint,
    string Status,
    Guid RegionId,
    string RegionName);
