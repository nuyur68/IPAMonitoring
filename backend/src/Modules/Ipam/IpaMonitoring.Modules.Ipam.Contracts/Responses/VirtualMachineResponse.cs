namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record VirtualMachineResponse(
    Guid Id,
    string Name,
    Guid RegionId,
    string RegionName,
    Guid DatacenterId,
    string DatacenterName,
    string ClusterName,
    string? PrimaryIpAddress,
    int Cpu,
    int MemoryGb,
    string Status,
    string Description);
