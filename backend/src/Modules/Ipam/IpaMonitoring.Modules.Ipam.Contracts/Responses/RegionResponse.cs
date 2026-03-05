namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record RegionResponse(
    Guid Id,
    string Name,
    string Code,
    string Country,
    string City,
    string Address,
    Guid? ParentRegionId,
    string? ParentRegionName);
