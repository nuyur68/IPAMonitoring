namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record DatacenterResponse(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    string Address,
    string Description,
    int RackCount);
