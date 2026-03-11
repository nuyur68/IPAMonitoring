namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record NetworkDeviceDto(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    Guid DatacenterId,
    string DatacenterName,
    Guid? RackId,
    string? RackName,
    int? RackUnitStart,
    int RackUnitSize,
    string Category,
    string Description,
    int InterfaceCount);
