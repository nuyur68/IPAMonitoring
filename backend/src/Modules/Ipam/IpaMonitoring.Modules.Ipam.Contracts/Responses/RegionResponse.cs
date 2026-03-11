namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record RegionResponse(
    Guid Id,
    string Name,
    string Description,
    int DatacenterCount);
