namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record RackDto(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    Guid DatacenterId,
    string DatacenterName,
    string Identifier,
    int UnitCount,
    int DeviceCount,
    string Description);
