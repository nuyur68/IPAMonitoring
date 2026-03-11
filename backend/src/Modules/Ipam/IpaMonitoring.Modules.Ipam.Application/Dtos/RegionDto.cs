namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record RegionDto(
    Guid Id,
    string Name,
    string Description,
    int DatacenterCount);
