namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record CorporateVpnResponse(
    Guid Id,
    string Name,
    string VpnType,
    int DeviceCount,
    string DeviceIdsCsv,
    string DeviceNames);
