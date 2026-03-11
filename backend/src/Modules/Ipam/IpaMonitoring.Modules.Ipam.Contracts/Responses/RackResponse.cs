namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record RackResponse(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    Guid DatacenterId,
    string DatacenterName,
    string Identifier,
    int UnitCount,
    int DeviceCount,
    string Description);
