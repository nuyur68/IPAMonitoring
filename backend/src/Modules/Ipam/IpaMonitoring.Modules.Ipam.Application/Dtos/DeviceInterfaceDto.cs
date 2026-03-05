namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record DeviceInterfaceDto(
    Guid Id,
    Guid DeviceId,
    string DeviceName,
    string Name,
    string InterfaceType,
    int SpeedMbps,
    bool IsUp,
    string ConnectedTo);
