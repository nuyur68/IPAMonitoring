namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record RackResponse(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    string Row,
    int CapacityUnits,
    int OccupiedUnits,
    int FreeUnits);
