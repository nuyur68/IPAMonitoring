namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record CableResponse(
    Guid Id,
    string Name,
    Guid DeviceId,
    string DeviceName,
    Guid? InterfaceId,
    string? InterfaceName,
    string CableType,
    string Note);
