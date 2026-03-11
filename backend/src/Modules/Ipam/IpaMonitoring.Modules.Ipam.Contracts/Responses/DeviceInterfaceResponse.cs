namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record DeviceInterfaceResponse(
    Guid Id,
    string Name,
    Guid DeviceId,
    string DeviceName,
    string InterfaceType,
    Guid? CableId,
    string? CableName,
    string Description);
