namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record VlanResponse(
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
