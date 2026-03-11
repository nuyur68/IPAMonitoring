namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record DeviceInterfaceDto(
    Guid Id,
    string Name,
    Guid DeviceId,
    string DeviceName,
    string InterfaceType,
    Guid? CableId,
    string? CableName,
    string Description);
