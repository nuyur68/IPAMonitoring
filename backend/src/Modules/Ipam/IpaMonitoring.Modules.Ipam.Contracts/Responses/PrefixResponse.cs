namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record PrefixResponse(
    Guid Id,
    string Prefix,
    int ChildCount,
    Guid RegionId,
    string RegionName,
    Guid DatacenterId,
    string DatacenterName,
    string Description);
