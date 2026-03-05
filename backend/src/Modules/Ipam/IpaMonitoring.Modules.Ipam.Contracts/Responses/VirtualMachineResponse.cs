namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record VirtualMachineResponse(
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
