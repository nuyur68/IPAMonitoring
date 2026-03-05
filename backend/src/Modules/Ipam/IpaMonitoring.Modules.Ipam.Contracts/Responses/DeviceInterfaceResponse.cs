namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record DeviceInterfaceResponse(
    Guid Id,
    Guid DeviceId,
    string DeviceName,
    string Name,
    string InterfaceType,
    int SpeedMbps,
    bool IsUp,
    string ConnectedTo);
