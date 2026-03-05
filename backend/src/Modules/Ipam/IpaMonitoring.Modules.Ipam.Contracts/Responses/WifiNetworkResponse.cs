namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record WifiNetworkResponse(
    Guid Id,
    string Ssid,
    Guid RegionId,
    string RegionName,
    string Security,
    Guid? VlanId,
    int? VlanNumber,
    string Controller,
    string CoverageZone);
