namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record NetworkDeviceResponse(
    Guid Id,
    string Name,
    string Category,
    string Vendor,
    string Model,
    Guid RegionId,
    string RegionName,
    Guid? RackId,
    string? RackName,
    string ManagementIp,
    string Status);
