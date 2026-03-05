namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record VirtualMachineDto(
    Guid Id,
    string Name,
    string Cluster,
    Guid RegionId,
    string RegionName,
    int Cpu,
    int MemoryGb,
    string Status,
    Guid? ProviderId,
    string? ProviderName,
    Guid? PrimaryIpId,
    string? PrimaryIpAddress);
