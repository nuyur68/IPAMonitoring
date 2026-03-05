namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record WifiNetworkDto(
    Guid Id,
    string Ssid,
    Guid RegionId,
    string RegionName,
    string Security,
    Guid? VlanId,
    int? VlanNumber,
    string Controller,
    string CoverageZone);
