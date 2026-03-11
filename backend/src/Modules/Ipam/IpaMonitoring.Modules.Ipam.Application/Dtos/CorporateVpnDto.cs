namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record CorporateVpnDto(
    Guid Id,
    string Name,
    string VpnType,
    int DeviceCount,
    string DeviceIdsCsv,
    string DeviceNames);
