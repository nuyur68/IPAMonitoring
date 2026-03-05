namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record NetworkDeviceDto(
    Guid Id,
    string Name,
    string Category,
    string Vendor,
    string Model,
    Guid RegionId,
    string RegionName,
    Guid? RackId,
    string? RackName,
    string ManagementIp,
    string Status);
