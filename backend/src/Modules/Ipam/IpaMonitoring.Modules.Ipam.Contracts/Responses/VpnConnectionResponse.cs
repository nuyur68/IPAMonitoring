namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record VpnConnectionResponse(
    Guid Id,
    string Name,
    string VpnType,
    string LocalEndpoint,
    string RemoteEndpoint,
    string Status,
    Guid RegionId,
    string RegionName);
