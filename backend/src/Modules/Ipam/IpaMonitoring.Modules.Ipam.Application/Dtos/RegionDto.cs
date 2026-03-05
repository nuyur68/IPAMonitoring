namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record RegionDto(
    Guid Id,
    string Name,
    string Code,
    string Country,
    string City,
    string Address,
    Guid? ParentRegionId,
    string? ParentRegionName);
