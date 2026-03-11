namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record VlanDto(
    Guid Id,
    int Number,
    string Name,
    Guid RegionId,
    string RegionName,
    Guid DatacenterId,
    string DatacenterName,
    Guid? PrefixId,
    string? Prefix,
    string Description);
