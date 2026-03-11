namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record VpnConnectionDto(
    Guid Id,
    string Name,
    Guid DatacenterId,
    string DatacenterName,
    Guid DeviceId,
    string DeviceName,
    string VpnType,
    string Description);
