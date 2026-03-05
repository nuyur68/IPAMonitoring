namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record RackDto(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    string Row,
    int CapacityUnits,
    int OccupiedUnits,
    int FreeUnits);
