namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record DevicePowerFeedDto(
    Guid Id,
    Guid DeviceId,
    string DeviceName,
    string FeedName,
    string Source,
    int Voltage,
    int PowerWatts,
    bool IsRedundant);
