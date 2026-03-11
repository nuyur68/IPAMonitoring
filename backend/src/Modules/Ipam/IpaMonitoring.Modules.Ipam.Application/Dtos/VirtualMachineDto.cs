namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record VirtualMachineDto(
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
