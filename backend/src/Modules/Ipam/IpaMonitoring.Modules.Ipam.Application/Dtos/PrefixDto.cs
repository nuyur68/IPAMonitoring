namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record PrefixDto(
    Guid Id,
    string Prefix,
    int ChildCount,
    Guid RegionId,
    string RegionName,
    Guid DatacenterId,
    string DatacenterName,
    string Description);
