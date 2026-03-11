namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record CableDto(
    Guid Id,
    string Name,
    Guid DeviceId,
    string DeviceName,
    Guid? InterfaceId,
    string? InterfaceName,
    string CableType,
    string Note);
