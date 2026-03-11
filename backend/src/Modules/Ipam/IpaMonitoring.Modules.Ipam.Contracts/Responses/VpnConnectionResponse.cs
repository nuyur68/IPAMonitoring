namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record VpnConnectionResponse(
    Guid Id,
    string Name,
    Guid DatacenterId,
    string DatacenterName,
    Guid DeviceId,
    string DeviceName,
    string VpnType,
    string Description);
