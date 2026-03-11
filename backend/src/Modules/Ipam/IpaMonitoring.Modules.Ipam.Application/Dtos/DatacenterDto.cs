namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record DatacenterDto(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    string Address,
    string Description,
    int RackCount);
